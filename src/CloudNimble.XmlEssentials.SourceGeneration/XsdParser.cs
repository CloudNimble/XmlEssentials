using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reads W3C XML Schema AdditionalFiles into POCO and context specs.
    /// </summary>
    internal static class XsdParser
    {

        #region Fields

        /// <summary>
        /// The CLR type of a value that names its element, which a member holds when two of its elements have one type.
        /// </summary>
        internal const string NamedValue = "global::CloudNimble.Text.Xml.Serialization.XmlNamedValue";

        internal const string Xs = "http://www.w3.org/2001/XMLSchema";

        #endregion

        #region Public Methods

        /// <summary>
        /// Builds generated types from <paramref name="files"/>.
        /// </summary>
        /// <param name="files">The AdditionalFiles (path, text, namespace, context name).</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <returns>POCO sources and context specs.</returns>
        internal static (List<(string Hint, string Source)> Pocos, List<ContextSpec> Contexts) Build(
            List<XsdFileInput> files,
            List<Diagnostic> diagnostics)
        {
            var byFileName = new Dictionary<string, XsdFileInput>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                byFileName[Path.GetFileName(file.Path)] = file;
            }

            var pocos = new List<(string Hint, string Source)>();
            var contexts = new List<ContextSpec>();
            var run = new XsdParseRun();
            var parsed = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
            // A class is known by its namespace and its name, so the names in use are kept for each namespace.
            // Two schema files that generate into different namespaces may each have a class called Order.
            var classNamesByNamespace = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var writtenByNamespace = new Dictionary<string, Dictionary<string, (XElement Declaration, string RootName)>>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                // A diagnostic about a file points at the place in it, or at its start when there is no place.
                var source = new XsdSource(file.Path, file.Text ?? "");
                if (file.Text is null)
                {
                    diagnostics.Add(XsdMessages.SchemaUnreadable.Create(source.Start, Path.GetFileName(file.Path)));
                    continue;
                }

                // The keyword of the first declaration is the place: a document type declaration, or an entity
                // declaration outside one.
                var dtd = file.Text.IndexOf("<!DOCTYPE", StringComparison.OrdinalIgnoreCase);
                dtd = dtd >= 0 ? dtd : file.Text.IndexOf("<!ENTITY", StringComparison.OrdinalIgnoreCase);
                if (dtd >= 0)
                {
                    diagnostics.Add(XsdMessages.SchemaWithDtd.Create(source.LocateName(dtd + 2), Path.GetFileName(file.Path)));
                    continue;
                }

                XElement root;
                try
                {
                    root = ReadDocument(file.Text);
                }
                catch (XmlException ex)
                {
                    // The message of the reader ends with a period, and the message of the diagnostic goes on after it.
                    diagnostics.Add(XsdMessages.NotWellFormed.Create(source.Locate(ex), Path.GetFileName(file.Path), ex.Message.TrimEnd('.')));
                    continue;
                }

                root.Document!.AddAnnotation(source);

                // A schema document is an xs:schema element (XML Schema Part 1, 3.15.2). Anything else in an .xsd
                // file is some other document, and what it holds is not read as schema components.
                if (root.Name.NamespaceName != Xs || root.Name.LocalName != "schema")
                {
                    diagnostics.Add(XsdMessages.NotSchema.Create(root.GetLocation(), Path.GetFileName(file.Path), root.Name.LocalName, NamespacePhrase(root.Name), Xs));
                    continue;
                }

                RemoveInvalidConstructs(root, Path.GetFileName(file.Path), Path.GetFileName(file.Path), diagnostics);
                parsed[file.Path] = root;
            }

            foreach (var file in files)
            {
                if (!parsed.TryGetValue(file.Path, out var root))
                {
                    continue;
                }

                var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { file.Path };
                ResolveIncludes(root, file, byFileName, parsed, included, run, diagnostics);
                // XsdGenerator gives every file a namespace: its metadata, the root namespace, or XmlEssentials.Generated.
                var ns = file.NamespaceName;
                var contextName = string.IsNullOrWhiteSpace(file.ContextName)
                    ? Naming.ToUpperFirst(Sanitize(Path.GetFileNameWithoutExtension(file.Path))) + "XmlContext"
                    : file.ContextName;
                if (!classNamesByNamespace.TryGetValue(ns, out var classNames))
                {
                    classNames = new HashSet<string>(StringComparer.Ordinal);
                    classNamesByNamespace[ns] = classNames;
                }

                if (!writtenByNamespace.TryGetValue(ns, out var writtenClasses))
                {
                    writtenClasses = new Dictionary<string, (XElement Declaration, string RootName)>(StringComparer.Ordinal);
                    writtenByNamespace[ns] = writtenClasses;
                }

                var result = EmitSchema(root, run, ns, contextName, Path.GetFileName(file.Path), classNames, writtenClasses, diagnostics);
                pocos.AddRange(result.Pocos);
                if (result.Context is { } context)
                {
                    contexts.Add(context);
                }
            }

            return (pocos, contexts);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Resolves <c>xs:include</c> / <c>xs:import</c> against AdditionalFiles.
        /// </summary>
        /// <param name="root">The schema root.</param>
        /// <param name="file">The current file.</param>
        /// <param name="byFileName">AdditionalFiles by file name.</param>
        /// <param name="parsed">Parsed roots.</param>
        /// <param name="included">Already merged paths.</param>
        /// <param name="run">The state of the run, which holds the components of each schema.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <remarks>
        /// The components of an included file are added to the components of <paramref name="root"/>. They stay in
        /// the document of their own file, so a prefix in them means what that file declares.
        /// </remarks>
        internal static void ResolveIncludes(
            XElement root,
            XsdFileInput file,
            Dictionary<string, XsdFileInput> byFileName,
            Dictionary<string, XElement> parsed,
            HashSet<string> included,
            XsdParseRun run,
            List<Diagnostic> diagnostics)
        {
            var components = run.ComponentsOf(root);
            var pending = new List<XElement>();
            foreach (var child in components)
            {
                // Each component is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (child.Name.LocalName is not "include" and not "import")
                {
                    continue;
                }

                var location = child.Attr("schemaLocation");
                if (string.IsNullOrWhiteSpace(location))
                {
                    diagnostics.Add(XsdMessages.IncludeWithoutLocation.Create(child.GetLocation(), child.Name.LocalName, Path.GetFileName(file.Path)));
                    continue;
                }

                var schemaLocation = location!;
                if (schemaLocation.IndexOf("://", StringComparison.Ordinal) >= 0)
                {
                    diagnostics.Add(XsdMessages.RemoteLocation.Create(child.AttributeNode("schemaLocation").GetLocation(), schemaLocation));
                    continue;
                }

                var name = Path.GetFileName(schemaLocation.Replace('/', Path.DirectorySeparatorChar));
                if (!byFileName.TryGetValue(name, out var other) || !parsed.TryGetValue(other.Path, out var otherRoot))
                {
                    diagnostics.Add(XsdMessages.NotAdditionalFile.Create(child.AttributeNode("schemaLocation").GetLocation(), schemaLocation));
                    continue;
                }

                if (!included.Add(other.Path))
                {
                    continue;
                }

                ResolveIncludes(otherRoot, other, byFileName, parsed, included, run, diagnostics);
                pending.AddRange(run.ComponentsOf(otherRoot));
            }

            components.AddRange(pending);
        }

        /// <summary>
        /// Reports and removes the constructs XML Schema does not allow, so that the schema is mapped as if they
        /// were not there.
        /// </summary>
        /// <param name="parent">The schema, or an element inside it.</param>
        /// <param name="owner">The name of the nearest named declaration that holds <paramref name="parent"/>.</param>
        /// <param name="fileName">The schema file, which names the owner of a global declaration.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <remarks>
        /// A declaration with no name, a reference with no <c>ref</c>, a derivation with no <c>base</c>, a simple
        /// type restriction with neither or both of <c>base</c> and a simple type, and an occurrence that is not a
        /// number or whose minimum is above its maximum are each reported (XMLESS8101) and left out. A particle
        /// with <c>maxOccurs="0"</c> is valid and can never occur, so it is left out with no report. What is in an
        /// <c>xs:annotation</c> is not schema content and is not looked at. Each file is looked at once, as it is
        /// read and before another file includes it, so what it holds is reported once and under its own name.
        /// </remarks>
        internal static void RemoveInvalidConstructs(XElement parent, string owner, string fileName, List<Diagnostic> diagnostics)
        {
            var removed = new List<XElement>();
            foreach (var child in parent.Elements())
            {
                // Only xs:appinfo and xs:documentation, inside an xs:annotation, may hold elements of other
                // namespaces (XML Schema Part 1, 3.13.2). Such an element anywhere else is most often one whose
                // prefix was left off.
                if (child.Name.NamespaceName != Xs)
                {
                    diagnostics.Add(child.Name.NamespaceName.Length == 0
                        ? XsdMessages.UnprefixedElement.Create(child.GetLocation(), child.Name.LocalName, owner)
                        : XsdMessages.ForeignElement.Create(child.GetLocation(), child.Name.LocalName, owner, child.Name.NamespaceName));
                    removed.Add(child);
                    continue;
                }

                if (InvalidConstruct(child, parent, owner, fileName) is { } problem)
                {
                    diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.InvalidSchemaConstruct, problem.Node.GetLocation(), problem.Message));
                    removed.Add(child);
                    continue;
                }

                if (child.Attr("maxOccurs") is { } maxOccurs && TryOccurs(maxOccurs, out var max) && max == 0)
                {
                    removed.Add(child);
                    continue;
                }

                if (child.Name.LocalName != "annotation")
                {
                    var declares = child.Name.LocalName is "element" or "attribute" or "complexType" or "simpleType" or "group" or "attributeGroup";
                    RemoveInvalidConstructs(child, declares && child.Attr("name") is { Length: > 0 } name ? name : owner, fileName, diagnostics);
                }
            }

            // The children are removed once they have all been looked at, because the loop walks them in place.
            removed.Remove();
        }

        /// <summary>
        /// Returns what XML Schema does not allow in one construct.
        /// </summary>
        /// <param name="child">An element of the XML Schema namespace.</param>
        /// <param name="parent">The element that holds it.</param>
        /// <param name="owner">The name of the nearest named declaration that holds it.</param>
        /// <param name="fileName">The schema file, which names the owner of a global declaration.</param>
        /// <returns>
        /// The node the problem is in and the message, or null when the construct is allowed. The node is the
        /// attribute whose value is wrong, or the element when what is wrong is what the element holds.
        /// </returns>
        internal static (XObject Node, string Message)? InvalidConstruct(XElement child, XElement parent, string owner, string fileName)
        {
            // The parent is the xs:schema document element or an element RemoveInvalidConstructs kept and went into,
            // so it is an element of XML Schema.
            var label = "xs:" + child.Name.LocalName;
            var isGlobal = parent.Name.LocalName is "schema" or "redefine";
            var name = child.Attr("name");
            var hasName = !string.IsNullOrWhiteSpace(name);
            var hasRef = !string.IsNullOrWhiteSpace(child.Attr("ref"));
            if (isGlobal && child.Name.LocalName is "element" or "attribute" or "complexType" or "simpleType" or "group" or "attributeGroup" && !hasName)
            {
                return (child, XsdMessages.GlobalWithoutName.Text(label, fileName));
            }

            if (!isGlobal && child.Name.LocalName is "element" or "attribute" && hasName == hasRef)
            {
                return (child, hasName
                    ? XsdMessages.NameAndRef.Text(label, name!, owner)
                    : XsdMessages.NameOrRefMissing.Text(label, owner));
            }

            if (!isGlobal && child.Name.LocalName is "group" or "attributeGroup" && !hasRef)
            {
                return (child, XsdMessages.ReferenceWithoutRef.Text(label, owner));
            }

            // A ref is a QName, and one with nothing after its prefix names no declaration.
            if (!isGlobal && hasRef && string.IsNullOrWhiteSpace(LocalName(child.Attr("ref")!)))
            {
                return (child.AttributeNode("ref"), XsdMessages.RefWithoutLocalName.Text(label, owner, child.Attr("ref")!));
            }

            if (child.Name.LocalName is "extension" or "restriction" && parent.Name.LocalName is "complexContent" or "simpleContent"
                && string.IsNullOrWhiteSpace(child.Attr("base")))
            {
                return (child, XsdMessages.DerivationWithoutBase.Text(label, owner));
            }

            if (child.Name.LocalName == "restriction" && parent.Name.LocalName == "simpleType")
            {
                var hasBase = !string.IsNullOrWhiteSpace(child.Attr("base"));
                var hasSimpleType = child.Elements().Any(static nested => nested.Name.NamespaceName == Xs && nested.Name.LocalName == "simpleType");
                if (hasBase == hasSimpleType)
                {
                    return (child, (hasBase ? XsdMessages.RestrictionWithBaseAndSimpleType : XsdMessages.RestrictionWithoutBase).Text(owner));
                }
            }

            var minOccurs = child.Attr("minOccurs");
            var maxOccurs = child.Attr("maxOccurs");
            if (minOccurs is null && maxOccurs is null)
            {
                return null;
            }

            var subject = "The " + label + (hasName ? " '" + name + "'" : hasRef ? " '" + LocalName(child.Attr("ref")!) + "'" : "") + " in '" + owner + "'";
            var min = 1m;
            var max = 1m;
            if (minOccurs is not null && !TryOccurs(minOccurs, out min))
            {
                return (child.AttributeNode("minOccurs"), XsdMessages.MinOccursNotNumber.Text(subject, minOccurs));
            }

            var unbounded = maxOccurs?.Trim() == "unbounded";
            if (maxOccurs is not null && !unbounded && !TryOccurs(maxOccurs, out max))
            {
                return (child.AttributeNode("maxOccurs"), XsdMessages.MaxOccursNotNumber.Text(subject, maxOccurs));
            }

            // The two values disagree with each other, and one of them may be the default, so the element is the place.
            return !unbounded && min > max
                ? (child, XsdMessages.MinAboveMax.Text(subject, minOccurs ?? "1", maxOccurs ?? "1"))
                : null;
        }

        /// <summary>
        /// Returns whether an attribute of type <c>xs:boolean</c> says true.
        /// </summary>
        /// <param name="value">The value, or null when the attribute is absent.</param>
        /// <returns><see langword="true"/> for <c>true</c> and <c>1</c>, the two lexical forms of true (XML Schema Part 2, 3.2.2.1).</returns>
        internal static bool IsTrue(string? value)
        {
            return value?.Trim() is "true" or "1";
        }

        /// <summary>
        /// Returns whether a particle may occur no times.
        /// </summary>
        /// <param name="particle">An element, group reference or compositor.</param>
        /// <returns><see langword="true"/> when <c>minOccurs</c> is zero, in any of its lexical forms.</returns>
        internal static bool MayBeAbsent(XElement particle)
        {
            return particle.Attr("minOccurs") is { } minOccurs && TryOccurs(minOccurs, out var min) && min == 0;
        }

        /// <summary>
        /// Reads a number of occurrences, a lexical form of <c>xs:nonNegativeInteger</c>.
        /// </summary>
        /// <param name="text">The value of <c>minOccurs</c> or <c>maxOccurs</c>.</param>
        /// <param name="value">Receives the number, or the largest <see cref="decimal"/> for one beyond it.</param>
        /// <returns><see langword="true"/> for digits with an optional sign that is <c>+</c>, or <c>-</c> before zeros only.</returns>
        internal static bool TryOccurs(string text, out decimal value)
        {
            value = 0;
            var trimmed = text.Trim();
            var start = trimmed.Length > 0 && trimmed[0] is '+' or '-' ? 1 : 0;
            if (start == trimmed.Length)
            {
                return false;
            }

            for (var index = start; index < trimmed.Length; index++)
            {
                if (trimmed[index] is < '0' or > '9')
                {
                    return false;
                }
            }

            var digits = trimmed.Substring(start).TrimStart('0');
            value = digits.Length == 0 ? 0 : digits.Length > 28 ? decimal.MaxValue : decimal.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
            return trimmed[0] != '-' || value == 0;
        }

        /// <summary>
        /// Returns the message for an element of XML Schema where the content model of its parent does not allow it,
        /// with the fix that keeps what it was most likely written for.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <returns>
        /// For a particle, that it belongs in a compositor; for the content of an annotation, that it belongs in one;
        /// for anything else, that it is to be removed.
        /// </returns>
        internal static XsdMessage Misplaced(string localName)
        {
            return localName switch
            {
                "element" or "any" => XsdMessages.ElementOutsideCompositor,
                "appinfo" or "documentation" => XsdMessages.OutsideAnnotation,
                _ => XsdMessages.NotAllowedHere,
            };
        }

        /// <summary>
        /// Returns the namespace of a name as a diagnostic says it.
        /// </summary>
        /// <param name="name">The name of an element.</param>
        /// <returns><c>no namespace</c>, or <c>the namespace '…'</c> with the namespace name.</returns>
        internal static string NamespacePhrase(XName name)
        {
            return name.NamespaceName.Length == 0 ? "no namespace" : "the namespace '" + name.NamespaceName + "'";
        }

        /// <summary>
        /// Reports each built-in type a schema names that XML Schema does not define, and each type in another
        /// namespace that the schema does not define.
        /// </summary>
        /// <param name="parent">The schema, or an element inside it.</param>
        /// <param name="children">The children of <paramref name="parent"/>: the components of a schema, with its includes merged.</param>
        /// <param name="owner">The name of the nearest named declaration that holds <paramref name="parent"/>.</param>
        /// <param name="bind">The bind context, with the types of the schema collected.</param>
        /// <param name="typesChecked">
        /// The elements checked already. A schema file that another includes holds the very elements of that file,
        /// so each is checked, and reported, once.
        /// </param>
        internal static void ReportUnknownTypes(XElement parent, IEnumerable<XElement> children, string owner, XsdBindContext bind, HashSet<XElement> typesChecked)
        {
            foreach (var child in children)
            {
                // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (child.Name.LocalName == "annotation" || !typesChecked.Add(child))
                {
                    continue;
                }

                foreach (var attribute in new[] { "type", "base", "itemType" })
                {
                    // The base of complex content that is not a complex type of the schema is reported where it is bound.
                    if (child.Attr(attribute) is not { } qname || (attribute == "base" && parent.Name.LocalName == "complexContent" && !child.IsXsdReference(attribute)))
                    {
                        continue;
                    }

                    if (child.HasUndeclaredPrefix(attribute))
                    {
                        // A prefix is followed by a colon: a name with no colon has no prefix to leave undeclared.
                        var trimmed = qname.Trim();
                        bind.Report(XsdMessages.UndeclaredPrefix, child.AttributeNode(attribute), trimmed, owner, trimmed.Substring(0, trimmed.IndexOf(':')));
                        continue;
                    }

                    var local = LocalName(qname);
                    if (child.IsXsdReference(attribute) ? XsdBuiltInTypes.ClrTypeOf(local) is null : !bind.ComplexTypes.ContainsKey(local) && !bind.SimpleTypes.ContainsKey(local) && local != "guid")
                    {
                        if (child.IsXsdReference(attribute))
                        {
                            bind.Report(XsdMessages.NotBuiltInType, child.AttributeNode(attribute), qname.Trim(), owner);
                        }
                        else
                        {
                            bind.Report(XsdMessages.TypeNotInSchema, child.AttributeNode(attribute), qname.Trim(), owner, local);
                        }
                    }
                }

                var declares = child.Name.LocalName is "element" or "attribute" or "complexType" or "simpleType" or "group" or "attributeGroup";
                ReportUnknownTypes(child, child.Elements(), declares && child.Attr("name") is { Length: > 0 } name ? name : owner, bind, typesChecked);
            }
        }

        /// <summary>
        /// Returns the C# expression for the value a member of a type holds when the document gives it no text.
        /// </summary>
        /// <param name="clrType">The CLR type of the member, not nullable.</param>
        /// <returns>The empty value of a reference type that has one, or an empty string, for no initializer.</returns>
        internal static string EmptyValue(string clrType)
        {
            return clrType switch
            {
                "string" => "\"\"",
                WellKnownTypeNames.ByteArrayKeyword => "global::System.Array.Empty<byte>()",
                WellKnownTypeNames.Uri => "new global::System.Uri(\"\", global::System.UriKind.Relative)",
                _ => "",
            };
        }

        /// <summary>
        /// Emits POCOs and a context for one schema document (with includes merged).
        /// </summary>
        /// <param name="root">The schema root.</param>
        /// <param name="run">The state of the run, which holds the components of the schema and what has been checked.</param>
        /// <param name="ns">The C# namespace.</param>
        /// <param name="contextName">The context type name.</param>
        /// <param name="fileName">The schema file name, for diagnostics.</param>
        /// <param name="classNames">The class names already used in <paramref name="ns"/>, by this schema file or an earlier one.</param>
        /// <param name="writtenClasses">The classes written for named complex types in <paramref name="ns"/>, by this schema file or an earlier one.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <returns>The POCOs and context.</returns>
        /// <remarks>
        /// A named complex type becomes a class named for the type. A global element of that type is the root
        /// name of that class; it gets no class of its own. A global element with an anonymous complex type becomes
        /// a class named for the element. A complex type that extends or restricts another named complex type
        /// becomes a class derived from that type's class, and the base class lists it as a derived type that
        /// <c>xsi:type</c> identifies.
        /// </remarks>
        internal static (List<(string Hint, string Source)> Pocos, ContextSpec? Context) EmitSchema(
            XElement root,
            XsdParseRun run,
            string ns,
            string contextName,
            string fileName,
            HashSet<string> classNames,
            Dictionary<string, (XElement Declaration, string RootName)> writtenClasses,
            List<Diagnostic> diagnostics)
        {
            var targetNs = root.Attr("targetNamespace") ?? "";
            var pocos = new List<(string Hint, string Source)>();
            var typeSpecs = new List<TypeSpec>();
            var bind = new XsdBindContext(ns, fileName, targetNs, classNames, writtenClasses, pocos, typeSpecs, diagnostics);
            var enumerations = new List<(string Key, List<string> Value, XElement Declaration)>();
            var globalElements = new List<XElement>();
            var components = run.ComponentsOf(root);
            // Each component is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var child in components)
            {
                // A redefinition changes the components of another schema, which documents then use, and none of them
                // is generated. A notation changes no document.
                if (child.Name.LocalName is "redefine" or "notation")
                {
                    bind.Report(child.Name.LocalName == "redefine" ? XsdMessages.RedefineNotRead : XsdMessages.NotationNotActedOn, child, fileName);
                    continue;
                }

                // An identity constraint belongs to an element declaration (XML Schema Part 1, 3.11.2), not to a schema.
                if (child.Name.LocalName is "key" or "keyref" or "unique")
                {
                    bind.Report(XsdMessages.IdentityConstraintOutsideElement, child, child.Name.LocalName, fileName);
                    continue;
                }

                var name = child.Attr("name");
                if (child.Name.LocalName == "element")
                {
                    globalElements.Add(child);
                    if (name is { Length: > 0 })
                    {
                        bind.GlobalElements[name] = child;
                    }

                    if (name is { Length: > 0 } && child.Attr("substitutionGroup") is { Length: > 0 } head)
                    {
                        if (!bind.Substitutes.TryGetValue(LocalName(head), out var substitutes))
                        {
                            substitutes = new List<string>();
                            bind.Substitutes[LocalName(head)] = substitutes;
                        }

                        substitutes.Add(name);
                    }

                    continue;
                }

                if (name is not { Length: > 0 })
                {
                    continue;
                }

                if (child.Name.LocalName == "complexType")
                {
                    // A schema has one type of a name. A second definition, here or in a file this one includes, is
                    // reported, and the first is the one generated.
                    if (bind.ComplexTypes.ContainsKey(name))
                    {
                        bind.Report(XmlDiagnosticDescriptors.DuplicateSchemaType, child.AttributeNode("name"), name);
                        continue;
                    }

                    bind.ComplexTypeOrder.Add(name);
                    bind.ComplexTypes[name] = child;
                }
                else if (child.Name.LocalName == "simpleType")
                {
                    bind.SimpleTypes[name] = child;
                    var values = ReadEnumerations(child);
                    if (values.Count > 0)
                    {
                        enumerations.Add((name, values, child));
                    }
                }
                else if (child.Name.LocalName == "attribute")
                {
                    bind.GlobalAttributes[name] = child;
                }
                else if (child.Name.LocalName == "group")
                {
                    bind.Groups[name] = child;
                }
                else if (child.Name.LocalName == "attributeGroup")
                {
                    bind.AttributeGroups[name] = child;
                }
            }

            // A member that names no namespace takes the default namespace in scope. That is the target
            // namespace everywhere when every element is in it. When some element of a complex type is in no
            // namespace, the default namespace changes on the way down, so each member names its own.
            ReportUnknownTypes(root, components, fileName, bind, run.TypesChecked);
            bind.ElementsQualified = root.Attr("elementFormDefault") == "qualified";
            bind.AttributesQualified = root.Attr("attributeFormDefault") == "qualified";
            bind.ExplicitNamespaces = targetNs.Length > 0 && (!bind.ElementsQualified || DeclaresUnqualifiedElement(components));
            foreach (var pair in enumerations)
            {
                bind.TypeMap[pair.Key] = "global::" + ns + "." + Sanitize(pair.Key);
                bind.EnumValues["global::" + ns + "." + Sanitize(pair.Key)] = pair.Value;
            }

            foreach (var typeName in bind.ComplexTypeOrder)
            {
                bind.TypeMap[typeName] = "global::" + ns + "." + Sanitize(typeName);
                if (NamedComplexBase(bind.ComplexTypes[typeName], bind) is { } baseName)
                {
                    bind.BaseOf[typeName] = baseName;
                }
            }

            // Every class a type derives from lists it, because a value declared as any of them may be of this type.
            foreach (var typeName in bind.ComplexTypeOrder)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal) { typeName };
                var current = typeName;
                while (bind.BaseOf.TryGetValue(current, out var baseName) && seen.Add(baseName))
                {
                    if (!bind.DerivedOf.TryGetValue(baseName, out var derived))
                    {
                        derived = new List<string>();
                        bind.DerivedOf[baseName] = derived;
                    }

                    derived.Add(typeName);
                    current = baseName;
                }
            }

            foreach (var typeName in bind.ComplexTypeOrder)
            {
                if (bind.DerivedOf.ContainsKey(typeName) || IsTrue(bind.ComplexTypes[typeName].Attr("abstract")))
                {
                    bind.PolymorphicClr.Add(bind.TypeMap[typeName]);
                }
            }

            foreach (var element in globalElements)
            {
                if (element.Attr("name") is { Length: > 0 } elementName
                    && NamedComplexType(element, "type", bind) is { } elementType)
                {
                    if (!bind.ElementsOfType.TryGetValue(elementType, out var users))
                    {
                        users = new List<string>();
                        bind.ElementsOfType[elementType] = users;
                    }

                    users.Add(elementName);
                }
            }

            foreach (var pair in enumerations)
            {
                var enumName = Sanitize(pair.Key);
                var shared = false;
                if (!classNames.Add(enumName))
                {
                    // An enumeration written for a schema file that includes this one, or that this one includes,
                    // is the same type, and this file's context lists it too.
                    shared = bind.WrittenClasses.TryGetValue(enumName, out var written) && ReferenceEquals(written.Declaration, pair.Declaration);
                    if (!shared)
                    {
                        bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, pair.Declaration.AttributeNode("name"), enumName);
                        continue;
                    }
                }

                if (!shared)
                {
                    bind.WrittenClasses[enumName] = (pair.Declaration, pair.Key);
                    pocos.Add((ns + "." + enumName + ".g.cs", EmitEnum(ns, enumName, pair.Declaration, pair.Value, bind)));
                }

                typeSpecs.Add(new TypeSpec("global::" + ns + "." + enumName, enumName, TypeSpecKind.Enumeration, true, false, false, new EquatableArray<MemberSpec>([]))
                {
                    Factory = TypeInfoFactory.Enumeration,
                });
            }

            foreach (var element in globalElements)
            {
                var elementName = element.Attr("name");
                if (string.IsNullOrWhiteSpace(elementName))
                {
                    continue;
                }

                if (!Naming.IsXmlName(elementName!))
                {
                    bind.Report(XmlDiagnosticDescriptors.InvalidSchemaName, element.AttributeNode("name"), elementName!);
                    continue;
                }


                if (element.Attr("type") is not null)
                {
                    if (NamedComplexType(element, "type", bind) is { } typeName)
                    {
                        EnsureType(typeName, bind);
                    }

                    continue;
                }

                if (InlineComplexType(element) is not { } complex)
                {
                    continue;
                }

                var className = Sanitize(elementName!);
                if (!classNames.Add(className))
                {
                    if (!bind.WrittenClasses.TryGetValue(className, out var written) || !ReferenceEquals(written.Declaration, complex))
                    {
                        bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, element.AttributeNode("name"), className);
                        continue;
                    }

                    // The class was written for a schema file that includes this one, or that this one includes.
                    // This file's context lists it too.
                    bind.ElementClasses.Add(className);
                    var detached = bind.Detached();
                    var known = detached.TypeSpecs.Count;
                    EmitClass(className, elementName!, complex, null, null, detached);
                    typeSpecs.AddRange(detached.TypeSpecs.GetRange(known, detached.TypeSpecs.Count - known));
                    continue;
                }

                bind.ElementClasses.Add(className);
                bind.WrittenClasses[className] = (complex, elementName!);
                EmitClass(className, elementName!, complex, null, ReadDocumentation(element) ?? ReadDocumentation(complex), bind);
            }

            foreach (var typeName in bind.ComplexTypeOrder)
            {
                EnsureType(typeName, bind);
            }


            if (typeSpecs.Count == 0)
            {
                return (pocos, null);
            }

            // The runtime library asks the context for the type info of each collection a member holds, so the
            // collection types are listed too, with their item types named.
            var listed = new HashSet<string>(StringComparer.Ordinal);
            var objectCount = typeSpecs.Count;
            var hasMixed = false;
            var hasNamed = false;
            for (var i = 0; i < objectCount; i++)
            {
                foreach (var member in typeSpecs[i].Members)
                {
                    hasMixed |= member.IsMixed;
                    hasNamed |= (member.IsCollection ? member.ItemTypeName : member.ClrTypeName) == NamedValue;
                }
            }

            if (hasNamed)
            {
                // A member that holds named values is of this type, which the runtime library asks the context for.
                var named = new[]
                {
                    new MemberSpec("Name", TypeRef.FromName("string", false), "Name", "", false, false, false, false, false, "", TypeRef.None, true, false, true, MemberIgnoreCondition.FromOptions, null, false, false),
                    new MemberSpec("Namespace", TypeRef.FromName("string", false), "Namespace", "", false, false, false, false, false, "", TypeRef.None, true, false, true, MemberIgnoreCondition.FromOptions, null, false, false),
                    new MemberSpec("Value", TypeRef.FromName("object", false), "Value", "", false, false, false, false, false, "", TypeRef.None, true, false, true, MemberIgnoreCondition.FromOptions, null, false, false),
                };
                typeSpecs.Add(new TypeSpec(NamedValue, "XmlNamedValue", TypeSpecKind.Object, false, true, false, new EquatableArray<MemberSpec>(named))
                {
                    Metadata = MetadataBuilder.BuildFromMembers(NamedValue, named),
                });
            }

            if (hasMixed)
            {
                // The text of mixed content is read as XmlMixedText, which the runtime library asks the context for.
                const string mixedText = "global::CloudNimble.Text.Xml.Serialization.XmlMixedText";
                var textMember = new MemberSpec("Text", TypeRef.FromName("string", false), "Text", "", false, true, false, false, false, "", TypeRef.None, true, false, true, MemberIgnoreCondition.FromOptions, null, false, false);
                typeSpecs.Add(new TypeSpec(mixedText, "XmlMixedText", TypeSpecKind.Object, false, true, false, new EquatableArray<MemberSpec>([textMember]))
                {
                    Metadata = MetadataBuilder.BuildFromMembers(mixedText, [textMember]),
                });
            }
            for (var i = 0; i < objectCount; i++)
            {
                foreach (var member in typeSpecs[i].Members)
                {
                    var declared = member.Type.Name;

                    // The nullable form of an enumeration has type info of its own, which wraps that of the enumeration.
                    if (member.Type.IsNullableValueType && IsEnumClr(declared, typeSpecs) && listed.Add(member.ClrTypeName))
                    {
                        typeSpecs.Add(new TypeSpec(member.ClrTypeName, TypeGraphWalker.RuntimeName(member.ClrTypeName), TypeSpecKind.RuntimeListed, true, true, false, new EquatableArray<MemberSpec>([]))
                        {
                            Factory = TypeInfoFactory.Nullable,
                            FactoryArguments = new EquatableArray<string>([declared]),
                        });
                    }

                    if (!member.IsCollection || member.IsExtensionData || !listed.Add(declared))
                    {
                        continue;
                    }

                    // Every collection member a schema gives is a List<T> the parser named, never an array.
                    typeSpecs.Add(new TypeSpec(declared, TypeGraphWalker.RuntimeName(declared), TypeSpecKind.RuntimeListed, false, true, false, new EquatableArray<MemberSpec>([]))
                    {
                        Factory = TypeInfoFactory.Collection,
                        FactoryArguments = new EquatableArray<string>([member.ItemTypeName]),
                    });
                }
            }

            var clrContext = "global::" + ns + "." + contextName;
            var context = new ContextSpec(
                clrContext,
                contextName,
                ns,
                "public",
                GenerationMode.Default,
                new OptionsSpec { DefaultNamespace = targetNs, HasSeed = !string.IsNullOrEmpty(targetNs) },
                new EquatableArray<TypeSpec>(typeSpecs.ToArray()))
            {
                EmitInheritance = true,
            };
            return (pocos, context);
        }

        /// <summary>
        /// Writes the class of a named complex type, once, after the class of the type it derives from.
        /// </summary>
        /// <param name="typeName">The name of the complex type.</param>
        /// <param name="bind">The bind context.</param>
        internal static void EnsureType(string typeName, XsdBindContext bind)
        {
            // A type that is being written already is its own base, which a schema does not allow. It is written
            // without that base.
            if (bind.Emitted.Contains(typeName) || !bind.InProgress.Add(typeName))
            {
                return;
            }

            var complex = bind.ComplexTypes[typeName];
            var className = Sanitize(typeName);
            if (!bind.ClassNames.Add(className))
            {
                if (bind.ElementClasses.Contains(className)
                    || !bind.WrittenClasses.TryGetValue(className, out var written)
                    || !ReferenceEquals(written.Declaration, complex))
                {
                    // Another class of this name exists: one for an element, or one written for another definition.
                    bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, complex.AttributeNode("name"), className);
                }
                else
                {
                    // The class was written for a schema file that includes this one, or that this one includes, or
                    // that includes the same file. This file is a schema of its own, so its context lists the type
                    // too, and the class keeps the root name it was written with.
                    if (bind.BaseOf.TryGetValue(typeName, out var baseName))
                    {
                        EnsureType(baseName, bind);
                    }

                    if (bind.ElementsOfType.TryGetValue(typeName, out var users) && !(users.Count == 1 && users[0] == written.RootName))
                    {
                        var names = new List<string> { written.RootName };
                        names.AddRange(users.FindAll(user => user != written.RootName));
                        bind.Report(XsdMessages.SharedType, complex, string.Join("', '", names), typeName, written.RootName);
                    }

                    var detached = bind.Detached();
                    var known = detached.TypeSpecs.Count;
                    EmitClass(className, written.RootName, complex, typeName, null, detached);
                    bind.TypeSpecs.AddRange(detached.TypeSpecs.GetRange(known, detached.TypeSpecs.Count - known));
                }
            }
            else
            {
                var rootName = typeName;
                if (bind.ElementsOfType.TryGetValue(typeName, out var users))
                {
                    rootName = users[0];
                    if (users.Count > 1)
                    {
                        bind.Report(XsdMessages.SharedType, complex, string.Join("', '", users), typeName, rootName);
                    }
                }

                bind.WrittenClasses[className] = (complex, rootName);
                EmitClass(className, rootName, complex, typeName, ReadDocumentation(complex), bind);
            }

            bind.InProgress.Remove(typeName);
            bind.Emitted.Add(typeName);
        }

        /// <summary>
        /// Writes one class and its type spec.
        /// </summary>
        /// <param name="className">The C# class name, which is already reserved.</param>
        /// <param name="rootName">The XML name of the element.</param>
        /// <param name="complex">The complex type.</param>
        /// <param name="typeName">The name of the complex type, or null for an anonymous one.</param>
        /// <param name="documentation">The documentation of the type, or null.</param>
        /// <param name="bind">The bind context.</param>
        internal static void EmitClass(string className, string rootName, XElement complex, string? typeName, string? documentation, XsdBindContext bind)
        {
            var inherited = new List<MemberSpec>();
            string? baseClr = null;
            if (NamedComplexBase(complex, bind) is { } baseName)
            {
                EnsureType(baseName, bind);
                if (bind.Members.TryGetValue(baseName, out var baseMembers))
                {
                    inherited = baseMembers;
                    baseClr = bind.TypeMap[baseName];
                }
            }

            var used = new HashSet<string>(StringComparer.Ordinal) { className };
            var inheritsMixed = false;
            foreach (var member in inherited)
            {
                used.Add(member.ClrName);
                inheritsMixed |= member.IsMixed;
            }

            var own = new List<MemberSpec>();
            var bound = BindType(complex, className, bind);
            foreach (var member in bound)
            {
                // A name the schema gives is taken before a name the generator made up is settled.
                if (member.Xsd is not { HasGeneratedName: true })
                {
                    used.Add(member.ClrName);
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal) { className };
            foreach (var inheritedMember in inherited)
            {
                seen.Add(inheritedMember.ClrName);
            }

            foreach (var candidate in bound)
            {
                var member = candidate;
                if (member.IsMixed && inheritsMixed)
                {
                    // The base class holds the content of the element already.
                    continue;
                }

                if (member.Xsd is { HasGeneratedName: true })
                {
                    var ident = member.ClrName;
                    for (var suffix = 2; used.Contains(ident); suffix++)
                    {
                        ident = member.ClrName + suffix;
                    }

                    used.Add(ident);
                    seen.Add(ident);
                    own.Add(Renamed(member, ident));
                    continue;
                }

                // A property cannot have the name of its class, of another property, or of a property of a base
                // class. An element and an attribute of one name are the usual cause.
                if (!seen.Add(member.ClrName))
                {
                    // A member keeps no node of its own, so the place is the type its class is written for.
                    bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, complex, className + "." + member.ClrName);
                    continue;
                }

                own.Add(member);
            }

            own = InWriteOrder(own);
            var all = new List<MemberSpec>(inherited);
            all.AddRange(own);
            all = InWriteOrder(all);
            var isAbstract = IsTrue(complex.Attr("abstract"));
            var derived = new List<KeyValuePair<string, string>>();
            if (typeName is not null && bind.DerivedOf.TryGetValue(typeName, out var derivedNames))
            {
                foreach (var derivedName in derivedNames)
                {
                    derived.Add(new KeyValuePair<string, string>(bind.TypeMap[derivedName], derivedName));
                }
            }

            var clrName = "global::" + bind.Namespace + "." + className;
            bind.Pocos.Add((bind.Namespace + "." + className + ".g.cs", EmitPoco(bind.Namespace, className, rootName, bind.TargetNamespace, own, documentation, baseClr, isAbstract, derived)));

            // The write fast path writes one element for a member, in the namespace in scope. Anything else is
            // written from the metadata: a value that may be of a derived class, a choice of elements, mixed
            // content, extension data, and an element or an item that names no namespace of its own.
            var fastPath = !isAbstract && derived.Count == 0;
            foreach (var member in all)
            {
                var valueType = (member.IsCollection ? member.ItemType : member.Type).Name;
                fastPath &= !member.IsExtensionData
                    && !member.IsMixed
                    && !bind.PolymorphicClr.Contains(valueType)
                    && member.Xsd is not ({ Choices: not null } or { IsUnqualified: true } or { ItemNamespace: not null });
            }

            // A required element that is never nil has no form for a null. The metadata describes every member, the
            // inherited ones too, on this class, so this class is the one the refusal names.
            var described = all.ConvertAll(member => member.NeverNil ? member with { NeverNilOwner = clrName } : member);
            bind.TypeSpecs.Add(new TypeSpec(clrName, className, TypeSpecKind.Object, false, true, fastPath, new EquatableArray<MemberSpec>(described.ToArray()))
            {
                Metadata = MetadataBuilder.BuildFromMembers(clrName, all, isAbstract),
                FastPath = fastPath,
            });
            if (typeName is not null)
            {
                bind.Members[typeName] = all;
            }
        }

        /// <summary>
        /// Returns a member the generator named, under another name.
        /// </summary>
        /// <param name="member">The member.</param>
        /// <param name="ident">The C# name, which is its XML name too: no element of the schema has it.</param>
        /// <returns>The member with the new name.</returns>
        internal static MemberSpec Renamed(MemberSpec member, string ident)
        {
            return member with { ClrName = ident, LocalName = ident, ItemLocalName = ident };
        }

        /// <summary>
        /// Returns the named complex type the anonymous complex type of an element extends or restricts.
        /// </summary>
        /// <param name="declaration">The element that declares the type.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>
        /// The name of the base type, or null when the element has no anonymous complex type or that type derives
        /// from no complex type of the schema.
        /// </returns>
        /// <remarks>
        /// The class of such a type derives from the class of that base, so a member that holds the element can be
        /// of the base's class.
        /// </remarks>
        internal static string? AnonymousBase(XElement declaration, XsdBindContext bind)
        {
            return InlineComplexType(declaration) is { } inline ? NamedComplexBase(inline, bind) : null;
        }

        /// <summary>
        /// Returns the named complex type a complex type extends or restricts.
        /// </summary>
        /// <param name="complex">The complex type.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The name of the base type, or null when the type derives from no complex type of the schema.</returns>
        internal static string? NamedComplexBase(XElement complex, XsdBindContext bind)
        {
            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var content in complex.Elements())
            {
                if (content.Name.LocalName is not ("complexContent" or "simpleContent"))
                {
                    continue;
                }

                foreach (var derivation in content.Elements())
                {
                    if (derivation.Name.LocalName is "extension" or "restriction"
                        && NamedComplexType(derivation, "base", bind) is { } baseName)
                    {
                        return baseName;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Binds what a complex type declares itself to members: its attributes and the elements of its content.
        /// </summary>
        /// <param name="complex">The complex type element.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The members, without those of a base type, in the order the schema declares them.</returns>
        /// <remarks>
        /// A type with mixed content has its attributes and one member that holds the text and the elements in
        /// the order of the document. The elements are not members of their own, because a member cannot say
        /// where among the text its element stood.
        /// </remarks>
        internal static List<MemberSpec> BindType(XElement complex, string owner, XsdBindContext bind)
        {
            var members = new List<MemberSpec>();
            var mixed = IsTrue(complex.Attr("mixed"));
            XElement? content = complex;
            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var child in complex.Elements())
            {
                if (child.Name.LocalName is not ("complexContent" or "simpleContent"))
                {
                    continue;
                }

                mixed |= IsTrue(child.Attr("mixed"));
                foreach (var derivation in child.Elements())
                {
                    if (derivation.Name.LocalName is not ("extension" or "restriction"))
                    {
                        continue;
                    }

                    // Every derivation left here names its base: one that names none is removed, and reported, first.
                    var baseName = LocalName(derivation.Attr("base")!);
                    var isNamedComplex = NamedComplexType(derivation, "base", bind) is not null;
                    if (isNamedComplex && derivation.Name.LocalName == "restriction")
                    {
                        // A restriction declares again what it keeps of its base, so it adds no member.
                        bind.Report(XsdMessages.RestrictionNotEnforced, derivation, owner, baseName);
                        content = null;
                    }
                    else
                    {
                        content = derivation;
                        if (child.Name.LocalName == "simpleContent" && !isNamedComplex)
                        {
                            // The text of the element is its value, which is never null: an empty element holds the
                            // empty string of the type, and xsi:nil makes the whole element null, not its value.
                            var valueClr = MapXsdType(derivation, "base", bind);
                            members.Add(new MemberSpec("Value", TypeRef.FromName(valueClr, false), "Value", "", false, true, false, false, false, "", TypeRef.None, false, false, true, MemberIgnoreCondition.FromOptions, null, false, false)
                            {
                                Xsd = new XsdMemberDetails { Initializer = EmptyValue(valueClr) },
                            });
                        }
                        else if (child.Name.LocalName == "complexContent" && !isNamedComplex && !(derivation.IsXsdReference("base") && baseName == "anyType"))
                        {
                            bind.Report(XsdMessages.BaseNotComplexType, derivation.AttributeNode("base"), baseName, owner);
                        }
                    }
                }
            }

            if (mixed)
            {
                var hasAttributeWildcard = content is not null && BindAttributes(content, owner, bind, members);
                // The content of an element that is present is never null: an empty element has no items.
                const string item = "global::CloudNimble.Text.Xml.Serialization.XmlMixedContentItem";
                const string contentType = "global::System.Collections.Generic.List<" + item + ">";
                members.Add(new MemberSpec("Content", TypeRef.FromName(contentType, false), "Content", "", false, false, false, true, false, "", TypeRef.FromName(item, false), false, false, true, MemberIgnoreCondition.FromOptions, null, false, true)
                {
                    Xsd = new XsdMemberDetails { Initializer = "new " + contentType + "()" },
                });

                // The content member holds the text and every child element, so the extension data of a mixed type
                // holds only the attributes no member names, which xs:anyAttribute allows.
                if (hasAttributeWildcard)
                {
                    EnsureExtensionData(members);
                }
            }
            else if (content is not null)
            {
                BindContent(content, owner, bind, members);
            }

            return members;
        }

        /// <summary>
        /// Binds the attributes of a complex type or an extension, and nothing else of it.
        /// </summary>
        /// <param name="content">The element that holds the attributes.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members, to which the attributes are added.</param>
        /// <returns>
        /// <see langword="true"/> when the type allows attributes no declaration names (<c>xs:anyAttribute</c>, in
        /// the type or in one of its attribute groups). The member for that is not added here.
        /// </returns>
        internal static bool BindAttributes(XElement content, string owner, XsdBindContext bind, List<MemberSpec> members)
        {
            var bound = new List<MemberSpec>();

            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var child in content.Elements())
            {
                if (child.Name.LocalName == "attribute")
                {
                    BindAttribute(child, bind, bound);
                }
                else if (child.Name.LocalName == "attributeGroup")
                {
                    BindAttributeGroup(child, owner, bind, bound, new HashSet<string>(StringComparer.Ordinal));
                }
                else if (child.Name.LocalName == "anyAttribute")
                {
                    EnsureExtensionData(bound);
                }
            }

            members.AddRange(bound.FindAll(static member => member.IsAttribute));
            return bound.Exists(static member => member.IsExtensionData);
        }

        /// <summary>
        /// Binds the children of a complex type, an extension, or an attribute group.
        /// </summary>
        /// <param name="content">The element that holds the particles and attributes.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        internal static void BindContent(XElement content, string owner, XsdBindContext bind, List<MemberSpec> members)
        {
            foreach (var child in content.Elements())
            {
                // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (child.Name.LocalName is "annotation" or "complexContent" or "simpleContent")
                {
                    continue;
                }

                if (child.Name.LocalName is "key" or "keyref" or "unique")
                {
                    // An identity constraint belongs to an element declaration, not to its type.
                    bind.Report(XsdMessages.IdentityConstraintOutsideElement, child, child.Name.LocalName, owner);
                }
                else if (child.Name.LocalName is "sequence" or "choice" or "all")
                {
                    BindCompositor(child, owner, bind, members, false, false, new HashSet<string>(StringComparer.Ordinal));
                }
                else if (child.Name.LocalName == "group")
                {
                    BindGroup(child, owner, bind, members, false, false, new HashSet<string>(StringComparer.Ordinal));
                }
                else if (child.Name.LocalName == "attribute")
                {
                    BindAttribute(child, bind, members);
                }
                else if (child.Name.LocalName == "attributeGroup")
                {
                    BindAttributeGroup(child, owner, bind, members, new HashSet<string>(StringComparer.Ordinal));
                }
                else if (child.Name.LocalName == "anyAttribute")
                {
                    EnsureExtensionData(members);
                }
                else if (child.Name.LocalName == "assert")
                {
                    // XML Schema 1.1 allows an assertion in a complex type and its derivations (Part 1, 3.4.2). It
                    // only validates, so the documents the generated type reads and writes stay the same.
                    bind.Report(XsdMessages.NotActedOn, child, child.Name.LocalName, owner);
                }
                else if (child.Name.LocalName == "openContent")
                {
                    // XML Schema 1.1 allows open content there too. The elements it lets in have no member to hold them.
                    bind.Report(XsdMessages.OpenContentNotRead, child, owner);
                }
                else
                {
                    bind.Report(Misplaced(child.Name.LocalName), child, child.Name.LocalName, owner);
                }
            }
        }

        /// <summary>
        /// Binds the particles of an <c>xs:sequence</c>, <c>xs:choice</c> or <c>xs:all</c>.
        /// </summary>
        /// <param name="compositor">The compositor.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        /// <param name="optional">Whether the particles may be absent because of what holds the compositor.</param>
        /// <param name="repeating">Whether the particles repeat because of what holds the compositor.</param>
        /// <param name="groups">The named groups being bound, which is how a group that holds itself is found.</param>
        /// <remarks>
        /// A choice, and a group that repeats, is one member when its particles are elements of different types:
        /// each element name stands for a type, and a list keeps the order of the document. When two of them have
        /// one type the type does not say which element a value is, so each element is a member of its own.
        /// </remarks>
        internal static void BindCompositor(XElement compositor, string owner, XsdBindContext bind, List<MemberSpec> members, bool optional, bool repeating, HashSet<string> groups)
        {
            // A choice of one element is that element. RemoveInvalidConstructs removed every element of another
            // namespace from a compositor as the file was read, so each particle is an element of XML Schema.
            var isChoice = compositor.Name.LocalName == "choice" && compositor.Elements().Count(static particle => particle.Name.LocalName != "annotation") > 1;
            var repeats = Repeats(compositor);
            optional |= MayBeAbsent(compositor);
            if (!repeating && (isChoice || repeats) && TryBindAsOneMember(compositor, owner, bind, members, optional, repeats))
            {
                return;
            }

            if (isChoice)
            {
                bind.Report(XsdMessages.ChoiceAsOptionalMembers, compositor, owner);
                optional = true;
            }

            if (repeats)
            {
                // One element that repeats is a list, and a list keeps its order.
                var particles = compositor.Elements().Where(static particle => particle.Name.LocalName != "annotation").ToList();
                if (!repeating && !(particles.Count == 1 && particles[0].Name.LocalName == "element"))
                {
                    // It holds a wildcard, or one element name with two types, so it cannot be one list of choices.
                    bind.Report(XsdMessages.RepeatingOrderLost, compositor.AttributeNode("maxOccurs"), compositor.Name.LocalName, owner);
                }

                repeating = true;
            }

            foreach (var particle in compositor.Elements())
            {
                // Each particle is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (particle.Name.LocalName == "annotation")
                {
                    continue;
                }

                if (particle.Name.LocalName == "element")
                {
                    BindParticle(particle, owner, bind, members, optional, repeating);
                }
                else if (particle.Name.LocalName == "any")
                {
                    EnsureExtensionData(members);
                }
                else if (particle.Name.LocalName is "sequence" or "choice" or "all")
                {
                    BindCompositor(particle, owner, bind, members, optional, repeating, groups);
                }
                else if (particle.Name.LocalName == "group")
                {
                    BindGroup(particle, owner, bind, members, optional, repeating, groups);
                }
                else
                {
                    // A compositor holds elements, wildcards, groups and other compositors (XML Schema Part 1, 3.8.2).
                    bind.Report(Misplaced(particle.Name.LocalName), particle, particle.Name.LocalName, owner);
                }
            }
        }

        /// <summary>
        /// Binds a choice, or a group that repeats, as one member that holds a choice of elements.
        /// </summary>
        /// <param name="compositor">The compositor.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        /// <param name="optional">Whether nothing of the compositor may be present.</param>
        /// <param name="isList">Whether the compositor repeats, so that the member is a list.</param>
        /// <returns>
        /// <see langword="false"/> when the compositor holds a wildcard, fewer than two elements, one element name
        /// with two types, or, for a choice that does not repeat, anything but single elements. Nothing is added then.
        /// </returns>
        /// <remarks>
        /// A value is written under the element of its type. When two of the elements have one CLR type, the type
        /// does not say which element a value is, so the member holds <c>XmlNamedValue</c>, where each value names
        /// its element. A group that repeats is one list whatever groups it holds inside, because the list keeps
        /// the order of the document, which is what separate members would lose.
        /// </remarks>
        internal static bool TryBindAsOneMember(XElement compositor, string owner, XsdBindContext bind, List<MemberSpec> members, bool optional, bool isList)
        {
            // First the elements are found. What is reported while finding them is reported again when the
            // particles become members of their own, so it is taken back if this does not work out.
            var reported = bind.Diagnostics.Count;
            var elements = new List<(XElement Particle, string Name, XElement Declaration, bool IsReference)>();
            var bound = TryCollectElements(compositor, owner, bind, elements, isList, new HashSet<string>(StringComparer.Ordinal));
            var found = bind.Diagnostics.Count;

            // Then their types. A class written for an anonymous type stays written, and so does what it reports.
            var alternatives = new List<XsdAlternative>();
            foreach (var (particle, name, declaration, isReference) in bound ? elements : new List<(XElement Particle, string Name, XElement Declaration, bool IsReference)>())
            {
                if (isReference && bind.Substitutes.ContainsKey(name))
                {
                    CollectSubstitutes(name, owner, bind, alternatives, new HashSet<string>(StringComparer.Ordinal));
                    continue;
                }

                var typeName = NamedComplexType(declaration, "type", bind);
                alternatives.Add(new XsdAlternative(name, ElementNamespace(particle, isReference, bind), ResolveElementType(declaration, isReference, owner, name, bind), typeName)
                {
                    AnonymousBase = AnonymousBase(declaration, bind),
                });
            }

            // One element is an element: a sequence of one that repeats is a list of it, which needs no choice.
            if (!bound || !TryMergeAlternatives(alternatives) || alternatives.Count < 2)
            {
                bind.Diagnostics.RemoveRange(reported, found - reported);
                return false;
            }

            // The name is the generator's, so EmitClass makes it give way to the names the schema gives.
            var ident = isList ? "Items" : "Item";
            AddChoice(members, ident, ident, HaveDifferentTypes(alternatives) ? CommonType(alternatives, bind) : NamedValue, alternatives, isList, optional);
            var added = members[members.Count - 1];
            added.Xsd!.HasGeneratedName = true;
            return true;
        }

        /// <summary>
        /// Collects the element particles of a compositor.
        /// </summary>
        /// <param name="compositor">The compositor.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="elements">The list the elements are added to.</param>
        /// <param name="isList">Whether the compositor repeats, so that the groups inside it are followed.</param>
        /// <param name="groups">The named groups being followed, which is how a group that holds itself is found.</param>
        /// <returns>
        /// <see langword="false"/> for a wildcard, an element that cannot be resolved, and, in a choice that does
        /// not repeat, an element that repeats or a group: one value cannot hold those.
        /// </returns>
        internal static bool TryCollectElements(
            XElement compositor,
            string owner,
            XsdBindContext bind,
            List<(XElement Particle, string Name, XElement Declaration, bool IsReference)> elements,
            bool isList,
            HashSet<string> groups)
        {
            foreach (var particle in compositor.Elements())
            {
                // Each particle is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (particle.Name.LocalName == "annotation")
                {
                    continue;
                }

                if (particle.Name.LocalName == "element")
                {
                    if ((!isList && Repeats(particle)) || !TryResolveElement(particle, owner, bind, out var name, out var declaration, out var isReference))
                    {
                        return false;
                    }

                    elements.Add((particle, name, declaration, isReference));
                    continue;
                }

                if (!isList)
                {
                    return false;
                }

                if (particle.Name.LocalName is "sequence" or "choice" or "all")
                {
                    if (!TryCollectElements(particle, owner, bind, elements, isList, groups))
                    {
                        return false;
                    }

                    continue;
                }

                // A reference to a named group stands for the particles of the group. Anything else (a wildcard)
                // has no element name to stand for a type. A group reference has a ref: one with none is reported
                // and removed as the file is read (InvalidConstruct), and nothing puts elements in the tree later.
                if (particle.Name.LocalName != "group"
                    || !bind.Groups.TryGetValue(LocalName(particle.Attr("ref")!), out var group)
                    || !groups.Add(LocalName(particle.Attr("ref")!)))
                {
                    return false;
                }

                if (!TryCollectElements(group, owner, bind, elements, isList, groups))
                {
                    return false;
                }

                groups.Remove(LocalName(particle.Attr("ref")!));
            }

            return true;
        }

        /// <summary>
        /// Makes each element name appear once among the alternatives.
        /// </summary>
        /// <param name="alternatives">The alternatives, which may name one element more than once.</param>
        /// <returns><see langword="false"/> when one element name has two types, so that a name would not say which.</returns>
        internal static bool TryMergeAlternatives(List<XsdAlternative> alternatives)
        {
            for (var index = alternatives.Count - 1; index > 0; index--)
            {
                var earlier = alternatives.FindIndex(alternative => alternative.Name == alternatives[index].Name && alternative.Namespace == alternatives[index].Namespace);
                if (earlier == index)
                {
                    continue;
                }

                if (alternatives[earlier].ClrTypeName != alternatives[index].ClrTypeName)
                {
                    return false;
                }

                alternatives.RemoveAt(index);
            }

            return true;
        }

        /// <summary>
        /// Adds the member that holds a choice of elements.
        /// </summary>
        /// <param name="members">The members.</param>
        /// <param name="ident">The C# name of the member.</param>
        /// <param name="localName">The XML name of the member, which a value of the member's own type is written under.</param>
        /// <param name="declaredClr">The CLR type every alternative can be assigned to.</param>
        /// <param name="alternatives">The elements the member may hold.</param>
        /// <param name="isList">Whether the member holds many.</param>
        /// <param name="optional">Whether none of the elements need be present.</param>
        /// <remarks>
        /// One of the elements of a choice that must be there is always present, so its member is required and
        /// never null; a list of them is then required too, and otherwise an empty list when none is present.
        /// </remarks>
        internal static void AddChoice(List<MemberSpec> members, string ident, string localName, string declaredClr, List<XsdAlternative> alternatives, bool isList, bool optional)
        {
            var listType = "global::System.Collections.Generic.List<" + declaredClr + ">";
            var member = isList
                ? new MemberSpec(ident, TypeRef.FromName(listType, false), localName, "", false, false, false, true, false, localName, TypeRef.FromName(declaredClr, false), false, !optional, true, MemberIgnoreCondition.FromOptions, null, false, false)
                : new MemberSpec(ident, TypeRef.FromName(declaredClr, false), localName, "", false, false, false, false, false, localName, TypeRef.None, optional, !optional, true, optional ? MemberIgnoreCondition.WhenWritingNull : MemberIgnoreCondition.FromOptions, null, false, false);
            members.Add(member with { Xsd = new XsdMemberDetails { Choices = new EquatableArray<XsdAlternative>(alternatives.ToArray()), Initializer = isList && optional ? "new " + listType + "()" : "" } });
        }

        /// <summary>
        /// Returns whether no two alternatives have one CLR type.
        /// </summary>
        /// <param name="alternatives">The alternatives.</param>
        /// <returns><see langword="true"/> when the type of a value says which element it is.</returns>
        internal static bool HaveDifferentTypes(List<XsdAlternative> alternatives)
        {
            var types = new HashSet<string>(StringComparer.Ordinal);
            foreach (var alternative in alternatives)
            {
                if (!types.Add(alternative.ClrTypeName))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Returns the CLR type every alternative can be assigned to.
        /// </summary>
        /// <param name="alternatives">The alternatives.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>
        /// The class of the nearest complex type all of them derive from or are, or <c>object</c> when there is
        /// none or one of them is not of a named complex type.
        /// </returns>
        internal static string CommonType(List<XsdAlternative> alternatives, XsdBindContext bind)
        {
            List<string>? common = null;
            foreach (var alternative in alternatives)
            {
                // The class of an anonymous type derives from the class of its base, which is where its chain starts.
                if (alternative.NearestNamedType is not { } named)
                {
                    return "object";
                }

                var chain = new List<string>();
                for (string? current = named; current is not null && !chain.Contains(current); current = bind.BaseOf.TryGetValue(current, out var next) ? next : null)
                {
                    chain.Add(current);
                }

                common = common is null ? chain : common.FindAll(chain.Contains);
            }

            return common is { Count: > 0 } ? bind.TypeMap[common[0]] : "object";
        }

        /// <summary>
        /// Collects the elements that may stand where the head of a substitution group is referred to: the head,
        /// and every element that names it, or one that names it, as its substitution group.
        /// </summary>
        /// <param name="head">The name of the head element.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="alternatives">The list the elements are added to.</param>
        /// <param name="visited">The heads that have been followed.</param>
        /// <remarks>
        /// An element that is abstract cannot appear in a document, so it is not added; the elements that stand
        /// for it are.
        /// </remarks>
        internal static void CollectSubstitutes(string head, string owner, XsdBindContext bind, List<XsdAlternative> alternatives, HashSet<string> visited)
        {
            if (!visited.Add(head) || !bind.GlobalElements.TryGetValue(head, out var declaration))
            {
                return;
            }

            if (!IsTrue(declaration.Attr("abstract")))
            {
                var typeName = NamedComplexType(declaration, "type", bind);
                alternatives.Add(new XsdAlternative(head, bind.ExplicitNamespaces ? bind.TargetNamespace : null, ResolveElementType(declaration, true, owner, head, bind), typeName)
                {
                    AnonymousBase = AnonymousBase(declaration, bind),
                });
            }

            if (bind.Substitutes.TryGetValue(head, out var substitutes))
            {
                foreach (var substitute in substitutes)
                {
                    CollectSubstitutes(substitute, owner, bind, alternatives, visited);
                }
            }
        }

        /// <summary>
        /// Binds the particles of the named group an <c>xs:group ref</c> names.
        /// </summary>
        /// <param name="reference">The reference.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        /// <param name="optional">Whether the particles may be absent because of what holds the reference.</param>
        /// <param name="repeating">Whether the particles repeat because of what holds the reference.</param>
        /// <param name="groups">The named groups being bound.</param>
        internal static void BindGroup(XElement reference, string owner, XsdBindContext bind, List<MemberSpec> members, bool optional, bool repeating, HashSet<string> groups)
        {
            // A reference with no ref is reported and removed as the file is read (InvalidConstruct).
            var name = LocalName(reference.Attr("ref")!);
            if (!bind.Groups.TryGetValue(name, out var group))
            {
                bind.Report(XsdMessages.GroupNotInSchema, reference.AttributeNode("ref"), name, owner);
                return;
            }

            if (!groups.Add(name))
            {
                return;
            }

            optional |= MayBeAbsent(reference);
            if (Repeats(reference))
            {
                if (!repeating)
                {
                    bind.Report(XsdMessages.RepeatingOrderLost, reference.AttributeNode("maxOccurs"), reference.Name.LocalName, owner);
                }

                repeating = true;
            }

            foreach (var compositor in group.Elements())
            {
                // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
                if (compositor.Name.LocalName is "sequence" or "choice" or "all")
                {
                    BindCompositor(compositor, owner, bind, members, optional, repeating, groups);
                }
            }

            groups.Remove(name);
        }

        /// <summary>
        /// Binds the attributes of the named group an <c>xs:attributeGroup ref</c> names.
        /// </summary>
        /// <param name="reference">The reference.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        /// <param name="groups">The named groups being bound.</param>
        internal static void BindAttributeGroup(XElement reference, string owner, XsdBindContext bind, List<MemberSpec> members, HashSet<string> groups)
        {
            // A reference with no ref is reported and removed as the file is read (InvalidConstruct).
            var name = LocalName(reference.Attr("ref")!);
            if (!bind.AttributeGroups.TryGetValue(name, out var group))
            {
                bind.Report(XsdMessages.AttributeGroupNotInSchema, reference.AttributeNode("ref"), name, owner);
                return;
            }

            if (!groups.Add(name))
            {
                return;
            }

            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var child in group.Elements())
            {
                if (child.Name.LocalName == "attribute")
                {
                    BindAttribute(child, bind, members);
                }
                else if (child.Name.LocalName == "attributeGroup")
                {
                    BindAttributeGroup(child, owner, bind, members, groups);
                }
                else if (child.Name.LocalName == "anyAttribute")
                {
                    EnsureExtensionData(members);
                }
            }

            groups.Remove(name);
        }

        /// <summary>
        /// Binds one element particle.
        /// </summary>
        /// <param name="particle">The particle.</param>
        /// <param name="owner">The owning class name.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        /// <param name="optional">Whether the element may be absent because of what holds it.</param>
        /// <param name="repeating">Whether the element repeats because of what holds it.</param>
        internal static void BindParticle(XElement particle, string owner, XsdBindContext bind, List<MemberSpec> members, bool optional, bool repeating)
        {
            if (!TryResolveElement(particle, owner, bind, out var name, out var declaration, out var isReference))
            {
                return;
            }

            if (particle.Attr("substitutionGroup") is { Length: > 0 })
            {
                // Only a global element can be a member of a substitution group (XML Schema Part 1, 3.3.3).
                bind.Report(XsdMessages.LocalSubstitutionGroup, particle.AttributeNode("substitutionGroup"), name, owner);
            }

            optional |= MayBeAbsent(particle);
            var unbounded = repeating || Repeats(particle);
            var nillable = IsTrue(declaration.Attr("nillable"));
            var ident = Sanitize(name);
            var elementNamespace = ElementNamespace(particle, isReference, bind);
            var details = new XsdMemberDetails { IsUnqualified = elementNamespace is { Length: 0 } };
            if (isReference && bind.Substitutes.ContainsKey(name))
            {
                // Where the head of a substitution group is allowed, so is each element of the group.
                var substitutes = new List<XsdAlternative>();
                CollectSubstitutes(name, owner, bind, substitutes, new HashSet<string>(StringComparer.Ordinal));
                if (substitutes.Count > 0)
                {
                    // The type of each element of a substitution group derives from the type of its head (XML Schema
                    // Part 1, 3.3.6), so a member of the head's class holds them all. One whose type does not makes the
                    // schema invalid; it is reported, and the member holds object.
                    var headType = NamedComplexType(declaration, "type", bind);
                    var declared = "object";
                    if (headType is not null)
                    {
                        var outside = substitutes.FindAll(substitute => !(substitute.NearestNamedType is { } named && DerivesFrom(named, headType, bind)));
                        foreach (var substitute in outside)
                        {
                            bind.Report(XsdMessages.SubstituteNotDerived, bind.GlobalElements[substitute.Name], substitute.Name, headType, name);
                        }

                        declared = outside.Count == 0 ? bind.TypeMap[headType] : "object";
                    }

                    // One element that may stand there is that element, with its own type. Elements of one type
                    // are told apart by name, which a named value carries.
                    AddChoice(members, ident, name, substitutes.Count == 1 ? substitutes[0].ClrTypeName : HaveDifferentTypes(substitutes) ? declared : NamedValue, substitutes, unbounded, optional || nillable);
                }

                // With no element left to stand there, the head being abstract, nothing can appear.
                return;
            }

            // The elements that may stand for the head of a substitution group are a choice, which the member of
            // a class holds. The wrapper element becomes a class then, as any other anonymous type does.
            if (!unbounded
                && !isReference
                && InlineComplexType(declaration) is { } wrapper
                && WrappedItem(wrapper) is { } item
                && !(item.Attr("ref") is { } itemRef && bind.Substitutes.ContainsKey(LocalName(itemRef)))
                && TryResolveElement(item, owner + "_" + name, bind, out var itemName, out var itemDeclaration, out var itemIsReference))
            {
                // An element that holds nothing but one repeating element is the wrapper of a collection. As for any
                // element, required says it must be there and nillable that it may be nil: the list is null when the
                // wrapper may be absent or nil, and a wrapper that is not nillable is never nil, which leaves a null
                // out when it may be absent and refuses one when it must be there.
                var itemClr = ResolveElementType(itemDeclaration, itemIsReference, Sanitize(owner + "_" + name), itemName, bind);
                details.ItemNamespace = ElementNamespace(item, itemIsReference, bind);
                members.Add(new MemberSpec(
                    ident,
                    TypeRef.FromName("global::System.Collections.Generic.List<" + itemClr + ">", false),
                    name,
                    elementNamespace ?? "",
                    false,
                    false,
                    false,
                    true,
                    true,
                    itemName,
                    TypeRef.FromName(itemClr, false),
                    optional || nillable,
                    !optional,
                    true,
                    MemberIgnoreCondition.FromOptions,
                    null,
                    false,
                    false)
                {
                    NeverNil = !nillable,
                    Xsd = details,
                });
                return;
            }

            var clrType = ResolveElementType(declaration, isReference, owner, name, bind);
            if (unbounded)
            {
                // An element that repeats and is absent occurs no times, which is an empty list, not a null one. One
                // that must occur at least once is required.
                var listType = "global::System.Collections.Generic.List<" + clrType + ">";
                details.Initializer = optional ? "new " + listType + "()" : "";
                members.Add(new MemberSpec(ident, TypeRef.FromName(listType, false), name, elementNamespace ?? "", false, false, false, true, false, name, TypeRef.FromName(clrType, false), false, !optional, true, MemberIgnoreCondition.FromOptions, null, false, false)
                {
                    Xsd = details,
                });
                return;
            }

            // A default applies to an element that is present and empty, and an element that may be absent stays
            // absent, so only an element that must be present starts with its default.
            if (!optional)
            {
                details.Initializer = Initializer(particle, declaration, clrType, name, bind);
            }
            else
            {
                NoteValueConstraint(particle, declaration, name, bind);
            }

            // The member is null exactly when the schema allows the element to be absent or nil (XML Schema Part 1,
            // 3.9.4 and 3.3.4). An element that must be present is required, and required says nothing about nil.
            // Only nillable="true" allows xsi:nil, so an element that is not nillable is never nil, whenever its type
            // can hold null: xsi:nil on it is refused, and a null is left out when it may be absent and refused when
            // it must be there.
            var isValue = IsValueClr(clrType) || IsEnumClr(clrType, bind.TypeSpecs);
            var canBeNull = nillable || optional;
            members.Add(new MemberSpec(ident, TypeRef.FromName(clrType, isValue && canBeNull), name, elementNamespace ?? "", false, false, false, false, false, name, TypeRef.None, canBeNull, !optional, true, MemberIgnoreCondition.FromOptions, null, false, false)
            {
                NeverNil = !nillable && (!isValue || canBeNull),
                Xsd = details,
            });
        }

        /// <summary>
        /// Returns the namespace an element member names for itself.
        /// </summary>
        /// <param name="particle">The particle.</param>
        /// <param name="isReference">Whether the particle refers to a global element.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>
        /// <see langword="null"/> when members name no namespace, because every element of the schema is in the
        /// target namespace or there is none. Otherwise the target namespace, for a global element and for an
        /// element whose form is qualified, or an empty string for an element in no namespace.
        /// </returns>
        internal static string? ElementNamespace(XElement particle, bool isReference, XsdBindContext bind)
        {
            if (!bind.ExplicitNamespaces)
            {
                return null;
            }

            var qualified = isReference || (particle.Attr("form") is { } form ? form == "qualified" : bind.ElementsQualified);
            return qualified ? bind.TargetNamespace : "";
        }

        /// <summary>
        /// Returns whether a named complex type is another, or derives from it.
        /// </summary>
        /// <param name="typeName">The name of the type.</param>
        /// <param name="baseName">The name of the type it may derive from.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns><see langword="true"/> when a value of the one can be assigned to the other.</returns>
        internal static bool DerivesFrom(string typeName, string baseName, XsdBindContext bind)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var current = typeName; seen.Add(current); current = bind.BaseOf[current])
            {
                if (current == baseName)
                {
                    return true;
                }

                if (!bind.BaseOf.ContainsKey(current))
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether a schema declares an element of a complex type with <c>form="unqualified"</c>.
        /// </summary>
        /// <param name="elements">The components of the schema, or the children of an element inside it.</param>
        /// <returns><see langword="true"/> when some element says it is in no namespace.</returns>
        internal static bool DeclaresUnqualifiedElement(IEnumerable<XElement> elements)
        {
            foreach (var child in elements)
            {
                if ((child.Name.NamespaceName == Xs && child.Name.LocalName == "element" && child.Attr("form") == "unqualified") || DeclaresUnqualifiedElement(child.Elements()))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the name and the declaration of an element particle, which a <c>ref</c> takes from a global element.
        /// </summary>
        /// <param name="particle">The particle.</param>
        /// <param name="owner">The owning class name, for diagnostics.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="name">Receives the XML name.</param>
        /// <param name="declaration">Receives the element that declares the type.</param>
        /// <param name="isReference">Receives whether the particle refers to a global element.</param>
        /// <returns><see langword="true"/> if the particle can be bound.</returns>
        internal static bool TryResolveElement(XElement particle, string owner, XsdBindContext bind, out string name, out XElement declaration, out bool isReference)
        {
            declaration = particle;
            isReference = false;
            name = particle.Attr("name") ?? "";

            // A local element has a name or a ref whose local name is not empty, never both and never neither:
            // InvalidConstruct removed, and reported, any other.
            if (string.IsNullOrWhiteSpace(name))
            {
                name = LocalName(particle.Attr("ref")!);
                isReference = true;
                if (bind.GlobalElements.TryGetValue(name, out var global))
                {
                    declaration = global;
                }
                else
                {
                    bind.Report(XsdMessages.ElementNotInSchema, particle.AttributeNode("ref"), name, owner);
                }
            }

            if (!Naming.IsXmlName(name))
            {
                bind.Report(XmlDiagnosticDescriptors.InvalidSchemaName, particle.AttributeNode(isReference ? "ref" : "name"), name);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Returns the CLR type of the value of an element.
        /// </summary>
        /// <param name="declaration">The element that declares the type.</param>
        /// <param name="isReference">Whether the declaration is a global element a particle refers to.</param>
        /// <param name="owner">The owning class name, which names the class of an anonymous type.</param>
        /// <param name="name">The XML name of the element.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The fully qualified CLR type name.</returns>
        internal static string ResolveElementType(XElement declaration, bool isReference, string owner, string name, XsdBindContext bind)
        {
            if (declaration.Attr("type") is not null)
            {
                return MapXsdType(declaration, "type", bind);
            }

            if (InlineComplexType(declaration) is { } inline)
            {
                if (isReference)
                {
                    // The global element has a class of its own, named for the element.
                    return "global::" + bind.Namespace + "." + Sanitize(name);
                }

                var nestedName = Sanitize(owner + "_" + name);
                if (bind.NestedClasses.TryGetValue(nestedName, out var written) && ReferenceEquals(written, inline))
                {
                    // The element has been looked at before, and its class is written.
                }
                else if (bind.ClassNames.Add(nestedName))
                {
                    bind.NestedClasses.Add(nestedName, inline);
                    EmitClass(nestedName, name, inline, null, ReadDocumentation(inline), bind);
                }
                else
                {
                    bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, declaration.AttributeNode("name"), nestedName);
                }

                return "global::" + bind.Namespace + "." + nestedName;
            }

            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var nested in declaration.Elements())
            {
                if (nested.Name.LocalName == "simpleType")
                {
                    return MapSimpleType(nested, bind, new HashSet<string>(StringComparer.Ordinal));
                }
            }

            return "string";
        }

        /// <summary>
        /// Binds an <c>xs:attribute</c>.
        /// </summary>
        /// <param name="attribute">The attribute particle.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="members">The members.</param>
        internal static void BindAttribute(XElement attribute, XsdBindContext bind, List<MemberSpec> members)
        {
            if (attribute.Attr("use")?.Trim() == "prohibited")
            {
                return;
            }

            var declaration = attribute;
            var name = attribute.Attr("name");
            var isReference = false;

            // An attribute declared in a complex type is in no namespace unless its form is qualified. A global
            // attribute is in the target namespace, and so is a reference to one.
            var attributeNamespace = (attribute.Attr("form") is { } form ? form == "qualified" : bind.AttributesQualified) ? bind.TargetNamespace : "";

            // A local attribute has a name or a ref whose local name is not empty, never both and never neither:
            // InvalidConstruct removed, and reported, any other.
            if (string.IsNullOrWhiteSpace(name))
            {
                var attributeRef = attribute.Attr("ref")!;
                name = LocalName(attributeRef);
                isReference = true;
                attributeNamespace = bind.TargetNamespace;
                if (attributeRef.StartsWith("xml:", StringComparison.Ordinal))
                {
                    // xml:lang, xml:space and xml:base are declared by the XML namespace itself, and are text.
                    attributeNamespace = "http://www.w3.org/XML/1998/namespace";
                }
                else if (bind.GlobalAttributes.TryGetValue(name, out var global))
                {
                    declaration = global;
                }
                else
                {
                    bind.Report(XsdMessages.AttributeNotInSchema, attribute.AttributeNode("ref"), name!);
                }
            }

            if (!Naming.IsXmlName(name!))
            {
                bind.Report(XmlDiagnosticDescriptors.InvalidSchemaName, attribute.AttributeNode(isReference ? "ref" : "name"), name!);
                return;
            }

            var clrType = "string";
            if (declaration.Attr("type") is not null)
            {
                clrType = MapXsdType(declaration, "type", bind);
            }
            else
            {
                // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
                foreach (var nested in declaration.Elements())
                {
                    if (nested.Name.LocalName == "simpleType")
                    {
                        clrType = MapSimpleType(nested, bind, new HashSet<string>(StringComparer.Ordinal));
                    }
                }
            }

            // An attribute is optional unless use="required" (XML Schema Part 1, 3.2.3), so the member is null when
            // the attribute may be absent. One with a default is never absent: a document that leaves it out means
            // the default. A required attribute is a required member.
            var initializer = Initializer(attribute, declaration, clrType, name!, bind);
            var isValue = IsValueClr(clrType) || IsEnumClr(clrType, bind.TypeSpecs);
            var isRequired = attribute.Attr("use")?.Trim() == "required";
            var canBeNull = !isRequired && initializer.Length == 0;
            members.Add(new MemberSpec(Sanitize(name!), TypeRef.FromName(clrType, isValue && canBeNull), name!, attributeNamespace, true, false, false, false, false, "", TypeRef.None, canBeNull, isRequired, true, MemberIgnoreCondition.FromOptions, null, false, false)
            {
                Xsd = new XsdMemberDetails { Initializer = initializer },
            });
        }

        /// <summary>
        /// Returns the C# expression for the <c>default</c> or <c>fixed</c> value of an element or attribute.
        /// </summary>
        /// <param name="use">The particle or attribute use.</param>
        /// <param name="declaration">The declaration it refers to, or itself.</param>
        /// <param name="clrType">The CLR type of the member, not nullable.</param>
        /// <param name="name">The XML name.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>
        /// The expression, or an empty string when there is no value or the value cannot be written as a C#
        /// constant of the type, which is reported.
        /// </returns>
        internal static string Initializer(XElement use, XElement declaration, string clrType, string name, XsdBindContext bind)
        {
            foreach (var constraint in new[] { "default", "fixed" })
            {
                if ((use.Attribute(constraint) ?? declaration.Attribute(constraint)) is not { } given)
                {
                    continue;
                }

                var value = given.Value;
                if (TryLiteral(clrType, value, bind, out var literal))
                {
                    return literal;
                }

                bind.Report(XsdMessages.ValueConstraintNotApplied, given, constraint, value, name);
            }

            return "";
        }

        /// <summary>
        /// Writes a value of a schema as a C# constant of a CLR type.
        /// </summary>
        /// <param name="clrType">The CLR type.</param>
        /// <param name="value">The value, in the lexical form of the schema type.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="literal">Receives the C# expression.</param>
        /// <returns>
        /// <see langword="false"/> when the type has no constants (a date, a time, a GUID, a URI, binary data) or
        /// the value is not one of the type.
        /// </returns>
        internal static bool TryLiteral(string clrType, string value, XsdBindContext bind, out string literal)
        {
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            var text = value.Trim();
            literal = "";
            var kind = ScalarKinds.OfName(clrType);
            switch (kind)
            {
                case ScalarKind.String:
                    literal = "\"" + ContextEmitter.Escape(value) + "\"";
                    return true;
                case ScalarKind.Boolean:
                    literal = text is "true" or "1" ? "true" : "false";
                    return text is "true" or "1" or "false" or "0";
                case ScalarKind.SByte or ScalarKind.Int16 or ScalarKind.Int32 or ScalarKind.Int64:
                    if (!long.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out var signed)
                        || (kind is ScalarKind.SByte && (signed < sbyte.MinValue || signed > sbyte.MaxValue))
                        || (kind is ScalarKind.Int16 && (signed < short.MinValue || signed > short.MaxValue))
                        || (kind is ScalarKind.Int32 && (signed < int.MinValue || signed > int.MaxValue)))
                    {
                        return false;
                    }

                    literal = signed.ToString(invariant) + (kind is ScalarKind.Int64 ? "L" : "");
                    return true;
                case ScalarKind.Byte or ScalarKind.UInt16 or ScalarKind.UInt32 or ScalarKind.UInt64:
                    if (!ulong.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out var unsigned)
                        || (kind is ScalarKind.Byte && unsigned > byte.MaxValue)
                        || (kind is ScalarKind.UInt16 && unsigned > ushort.MaxValue)
                        || (kind is ScalarKind.UInt32 && unsigned > uint.MaxValue))
                    {
                        return false;
                    }

                    literal = unsigned.ToString(invariant) + (kind is ScalarKind.UInt64 ? "UL" : kind is ScalarKind.UInt32 ? "U" : "");
                    return true;
                case ScalarKind.Decimal:
                    if (!decimal.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint, invariant, out var number))
                    {
                        return false;
                    }

                    literal = number.ToString(invariant) + "M";
                    return true;
                case ScalarKind.Single or ScalarKind.Double:
                    var type = kind is ScalarKind.Single ? "float" : "double";
                    if (text is "INF" or "-INF" or "NaN")
                    {
                        literal = type + (text == "INF" ? ".PositiveInfinity" : text == "-INF" ? ".NegativeInfinity" : ".NaN");
                        return true;
                    }

                    // Only INF, -INF and NaN name the special values, and a number beyond the range of the type has
                    // no constant of it: C# has no literal for a float that rounds to infinity.
                    if (!double.TryParse(text, System.Globalization.NumberStyles.Float, invariant, out var real)
                        || double.IsInfinity(real)
                        || double.IsNaN(real)
                        || (kind is ScalarKind.Single && float.IsInfinity((float)real)))
                    {
                        return false;
                    }

                    literal = kind is ScalarKind.Single ?((float)real).ToString("R", invariant) + "F" : real.ToString("R", invariant) + "D";
                    return true;
                default:
                    if (bind.EnumValues.TryGetValue(clrType, out var values) && values.Contains(value))
                    {
                        literal = clrType + "." + Naming.Identifier(Sanitize(value));
                        return true;
                    }

                    return false;
            }
        }

        /// <summary>
        /// Reports a <c>default</c> or <c>fixed</c> value, which the generated member does not have.
        /// </summary>
        /// <param name="use">The particle or attribute use.</param>
        /// <param name="declaration">The declaration it refers to, or itself.</param>
        /// <param name="name">The XML name.</param>
        /// <param name="bind">The bind context.</param>
        internal static void NoteValueConstraint(XElement use, XElement declaration, string name, XsdBindContext bind)
        {
            foreach (var constraint in new[] { "default", "fixed" })
            {
                if ((use.Attribute(constraint) ?? declaration.Attribute(constraint)) is { } given)
                {
                    bind.Report(XsdMessages.ValueConstraintNotApplied, given, constraint, given.Value, name);
                }
            }
        }

        /// <summary>
        /// Returns the anonymous complex type of an element declaration.
        /// </summary>
        /// <param name="element">The element declaration.</param>
        /// <returns>The <c>xs:complexType</c> child, or null.</returns>
        internal static XElement? InlineComplexType(XElement element)
        {
            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var nested in element.Elements())
            {
                if (nested.Name.LocalName == "complexType")
                {
                    return nested;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the one repeating element a complex type holds, when it holds nothing else.
        /// </summary>
        /// <param name="complex">An anonymous complex type.</param>
        /// <returns>
        /// The element particle, or null when the type has an attribute, mixed content, a base type, or a content
        /// other than a sequence or a choice of one element, where the element or the group repeats.
        /// </returns>
        internal static XElement? WrappedItem(XElement complex)
        {
            if (IsTrue(complex.Attr("mixed")))
            {
                return null;
            }

            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            XElement? group = null;
            foreach (var child in complex.Elements())
            {
                if (child.Name.LocalName == "annotation")
                {
                    continue;
                }

                if (group is not null || child.Name.LocalName is not ("sequence" or "choice"))
                {
                    return null;
                }

                group = child;
            }

            XElement? item = null;
            foreach (var particle in group?.Elements() ?? [])
            {
                if (particle.Name.LocalName == "annotation")
                {
                    continue;
                }

                if (item is not null || particle.Name.LocalName != "element")
                {
                    return null;
                }

                item = particle;
            }

            // The element repeats, or the group that holds it alone does. Either way the wrapper holds a list.
            return item is not null && (Repeats(item) || Repeats(group!)) ? item : null;
        }

        /// <summary>
        /// Returns whether a particle may occur more than once.
        /// </summary>
        /// <param name="particle">The particle.</param>
        /// <returns><see langword="true"/> when <c>maxOccurs</c> is <c>unbounded</c> or more than one.</returns>
        internal static bool Repeats(XElement particle)
        {
            var maxOccurs = particle.Attr("maxOccurs") ?? "1";
            if (maxOccurs.Trim() == "unbounded")
            {
                return true;
            }

            // Every other value left here is a number: InvalidConstruct removed, and reported, any that is not.
            _ = TryOccurs(maxOccurs, out var max);
            return max > 1;
        }

        /// <summary>
        /// Returns members with the attributes first, then the text, then the elements, each in the order given.
        /// </summary>
        /// <param name="members">The members.</param>
        /// <returns>The members in the order they are written.</returns>
        internal static List<MemberSpec> InWriteOrder(List<MemberSpec> members)
        {
            // List<T>.Sort is not stable, and the order of the elements of a sequence is part of the schema.
            var ordered = new List<MemberSpec>(members.Count);
            for (var rank = 0; rank < 3; rank++)
            {
                foreach (var member in members)
                {
                    if ((member.IsAttribute ? 0 : member.IsText || member.IsCData ? 1 : 2) == rank)
                    {
                        ordered.Add(member);
                    }
                }
            }

            return ordered;
        }

        /// <summary>
        /// Ensures an extension-data member exists.
        /// </summary>
        /// <param name="members">The members.</param>
        internal static void EnsureExtensionData(List<MemberSpec> members)
        {
            foreach (var member in members)
            {
                if (member.IsExtensionData)
                {
                    return;
                }
            }

            members.Add(new MemberSpec("Extra", TypeRef.FromName("global::CloudNimble.Text.Xml.Serialization.XmlExtensionData", false), "Extra", "", false, false, false, false, false, "", TypeRef.None, true, false, true, MemberIgnoreCondition.FromOptions, null, true, false));
        }

        /// <summary>
        /// Maps the type a <c>type</c> or <c>base</c> attribute names to a CLR type name.
        /// </summary>
        /// <param name="element">The element that has the attribute.</param>
        /// <param name="attribute">The name of the attribute.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The fully qualified CLR type name.</returns>
        internal static string MapXsdType(XElement element, string attribute, XsdBindContext bind)
        {
            return MapXsdType(element, attribute, bind, new HashSet<string>(StringComparer.Ordinal));
        }

        /// <summary>
        /// Maps the type a <c>type</c> or <c>base</c> attribute names to a CLR type name.
        /// </summary>
        /// <param name="element">The element that has the attribute.</param>
        /// <param name="attribute">The name of the attribute.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="simpleTypes">The named simple types being mapped, which is how one that restricts itself is found.</param>
        /// <returns>The fully qualified CLR type name.</returns>
        /// <remarks>
        /// A name in the XML Schema namespace is a built-in type, whatever the schema itself defines: a type of
        /// the schema named <c>int</c> is not <c>xs:int</c>. Any other name is a type of the schema; one the schema
        /// does not define is text, and is reported where it is named.
        /// </remarks>
        internal static string MapXsdType(XElement element, string attribute, XsdBindContext bind, HashSet<string> simpleTypes)
        {
            var local = LocalName(element.Attr(attribute)!);
            if (element.IsXsdReference(attribute))
            {
                return XsdBuiltInTypes.ClrTypeOf(local) ?? "string";
            }

            // A prefix that nothing binds names no type, of the schema or of XML Schema, and is reported where it is named.
            if (element.HasUndeclaredPrefix(attribute))
            {
                return "string";
            }

            if (bind.TypeMap.TryGetValue(local, out var mapped))
            {
                return mapped;
            }

            // A named simple type that is not an enumeration has the CLR type of what it restricts.
            if (bind.SimpleTypes.TryGetValue(local, out var simpleType))
            {
                return simpleTypes.Add(local) ? MapSimpleType(simpleType, bind, simpleTypes) : "string";
            }

            // WCF and .NET schemas name a GUID type of their own namespace without defining it.
            return local == "guid" ? WellKnownTypeNames.Guid : "string";
        }


        /// <summary>
        /// Returns the named complex type of the schema that a <c>type</c> or <c>base</c> attribute names.
        /// </summary>
        /// <param name="element">The element that may have the attribute.</param>
        /// <param name="attribute">The name of the attribute.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The name of the complex type, or null when the attribute is absent or names no complex type of the schema.</returns>
        internal static string? NamedComplexType(XElement element, string attribute, XsdBindContext bind)
        {
            if (element.Attr(attribute) is not { } qname || element.IsXsdReference(attribute) || element.HasUndeclaredPrefix(attribute))
            {
                return null;
            }

            var local = LocalName(qname);
            return bind.ComplexTypes.ContainsKey(local) ? local : null;
        }

        /// <summary>
        /// Maps a simple type definition to a CLR type name.
        /// </summary>
        /// <param name="simpleType">The <c>xs:simpleType</c> element.</param>
        /// <param name="bind">The bind context.</param>
        /// <param name="simpleTypes">The named simple types being mapped.</param>
        /// <returns>The CLR type of what the type restricts, or <c>string</c> for a list or a union.</returns>
        internal static string MapSimpleType(XElement simpleType, XsdBindContext bind, HashSet<string> simpleTypes)
        {
            // Each child is an element of XML Schema: RemoveInvalidConstructs removed the others.
            foreach (var child in simpleType.Elements())
            {
                if (child.Name.LocalName != "restriction")
                {
                    continue;
                }

                // A restriction left here has a base or a simple type of its own: one with neither, or both, is
                // removed, and reported, first.
                if (child.Attr("base") is not null)
                {
                    return MapXsdType(child, "base", bind, simpleTypes);
                }

                return MapSimpleType(child.Elements().First(static nested => nested.Name.LocalName == "simpleType"), bind, simpleTypes);
            }

            return "string";
        }

        /// <summary>
        /// Returns whether <paramref name="clrType"/> is a non-nullable value type name.
        /// </summary>
        /// <param name="clrType">The CLR type name.</param>
        /// <returns><see langword="true"/> for value types.</returns>
        internal static bool IsValueClr(string clrType)
        {
            return ScalarKinds.IsValueType(ScalarKinds.OfName(clrType));
        }

        /// <summary>
        /// Returns whether <paramref name="clrType"/> is a generated enum.
        /// </summary>
        /// <param name="clrType">The CLR type name.</param>
        /// <param name="typeSpecs">The type specs collected so far.</param>
        /// <returns><see langword="true"/> for enums.</returns>
        internal static bool IsEnumClr(string clrType, List<TypeSpec> typeSpecs)
        {
            foreach (var spec in typeSpecs)
            {
                if (spec.Kind is TypeSpecKind.Enumeration && spec.ClrTypeName == clrType)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the local part of a QName.
        /// </summary>
        /// <param name="qname">The QName.</param>
        /// <returns>The local name.</returns>
        internal static string LocalName(string qname)
        {
            var colon = qname.IndexOf(':');
            return colon >= 0 ? qname.Substring(colon + 1) : qname;
        }

        /// <summary>
        /// Reads enumeration values from a simpleType restriction.
        /// </summary>
        /// <param name="simpleType">The simpleType element.</param>
        /// <returns>The values.</returns>
        internal static List<string> ReadEnumerations(XElement simpleType)
        {
            var values = new List<string>();
            foreach (var restriction in simpleType.Elements())
            {
                if (restriction.Name.LocalName != "restriction")
                {
                    continue;
                }

                foreach (var facet in restriction.Elements())
                {
                    if (facet.Name.LocalName == "enumeration" && facet.Attr("value") is { Length: > 0 } value)
                    {
                        values.Add(value);
                    }
                }
            }

            return values;
        }

        /// <summary>
        /// Reads the documentation of a declaration: the text of the first <c>xs:documentation</c> in its
        /// annotation that holds more than whitespace.
        /// </summary>
        /// <param name="element">The annotated element.</param>
        /// <returns>The documentation, or null when no <c>xs:documentation</c> of the declaration has words.</returns>
        /// <remarks>
        /// The text is that of the documentation and every element inside it, in document order, so the words of
        /// mixed content such as <c>&lt;b&gt;</c> or an XHTML paragraph are kept. Under <c>xml:space="preserve"</c>,
        /// on the documentation or an element around it, the author asked for the whitespace to be kept, and the
        /// text is returned as it is, line breaks and indentation included. Otherwise its ends are trimmed and each
        /// line break is a space, so the text is one line.
        /// </remarks>
        internal static string? ReadDocumentation(XElement element)
        {
            foreach (var child in element.Elements())
            {
                if (child.Name.LocalName != "annotation")
                {
                    continue;
                }

                foreach (var doc in child.Elements())
                {
                    if (doc.Name.LocalName == "documentation" && doc.Value is var text && !string.IsNullOrWhiteSpace(text))
                    {
                        return doc.PreservesSpace() ? text : text.Trim().Replace('\r', ' ').Replace('\n', ' ');
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Reads a schema document.
        /// </summary>
        /// <param name="xml">The text of the document.</param>
        /// <returns>The document element.</returns>
        /// <exception cref="XmlException">The text is not a well-formed document, or it contains a DTD.</exception>
        /// <remarks>
        /// A DTD is refused and nothing outside the text is resolved. Comments and processing instructions are
        /// left out, because nothing in a schema reads them. Text that is only whitespace is kept: the content of
        /// <c>xs:documentation</c> is mixed, and the whitespace between two of its elements separates their words.
        /// The rest of the parser reads elements and attributes only. Line information is kept on each element.
        /// </remarks>
        internal static XElement ReadDocument(string xml)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
            };
            using var reader = XmlReader.Create(new StringReader(xml), settings);

            // The reader checks a whole document: with no element it throws "Root element is missing.", so a
            // document that loads has a document element.
            return XDocument.Load(reader, LoadOptions.SetLineInfo).Root!;
        }

        /// <summary>
        /// Makes a valid C# identifier.
        /// </summary>
        /// <param name="name">The XML or file name.</param>
        /// <returns>The identifier.</returns>
        internal static string Sanitize(string name)
        {
            var chars = name.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_')
                {
                    chars[i] = '_';
                }
            }

            var ident = new string(chars);
            if (ident.Length == 0 || char.IsDigit(ident[0]))
            {
                ident = "_" + ident;
            }

            return ident;
        }

        /// <summary>
        /// Emits a POCO class.
        /// </summary>
        /// <param name="ns">The namespace.</param>
        /// <param name="className">The class name.</param>
        /// <param name="rootName">The XML root name.</param>
        /// <param name="rootNs">The XML namespace.</param>
        /// <param name="members">The members the class declares itself.</param>
        /// <param name="documentation">Optional documentation.</param>
        /// <param name="baseClr">The CLR name of the base class, or null.</param>
        /// <param name="isAbstract">Whether the class is abstract.</param>
        /// <param name="derived">The CLR name and the schema type name of each class that derives from this one.</param>
        /// <returns>The C# source.</returns>
        internal static string EmitPoco(
            string ns,
            string className,
            string rootName,
            string rootNs,
            List<MemberSpec> members,
            string? documentation,
            string? baseClr,
            bool isAbstract,
            List<KeyValuePair<string, string>> derived)
        {
            var builder = new System.Text.StringBuilder();
            builder.AppendLine("// <auto-generated/>");
            builder.AppendLine("#nullable enable");
            builder.AppendLine("using CloudNimble.Text.Xml;");
            builder.AppendLine("using CloudNimble.Text.Xml.Serialization;");
            builder.AppendLine();
            builder.Append("namespace ").Append(ns);
            builder.AppendLine();
            builder.AppendLine("{");
            builder.AppendLine();
            if (!string.IsNullOrWhiteSpace(documentation))
            {
                builder.AppendLine("    /// <summary>");
                foreach (var line in EscapeXmlDoc(documentation!).Split('\n'))
                {
                    builder.Append("    /// ").Append(line).AppendLine();
                }

                builder.AppendLine("    /// </summary>");
            }

            builder.Append("    [XmlRoot(\"").Append(ContextEmitter.Escape(rootName)).Append('"');
            if (!string.IsNullOrEmpty(rootNs))
            {
                builder.Append(", Namespace = \"").Append(ContextEmitter.Escape(rootNs)).Append('"');
            }

            builder.AppendLine(")]");
            if (derived.Count > 0)
            {
                // A value declared as this type may be of a type that extends it, which xsi:type names.
                builder.AppendLine("    [XmlPolymorphic(DiscriminatorPlacement = XmlDiscriminatorPlacement.XsiType)]");
                foreach (var pair in derived)
                {
                    builder.Append("    [XmlDerivedType<").Append(pair.Key).Append(">(\"").Append(ContextEmitter.Escape(pair.Value)).AppendLine("\")]");
                }
            }

            builder.Append("    public ").Append(isAbstract ? "abstract " : "").Append("partial class ").Append(className);
            if (baseClr is not null)
            {
                builder.Append(" : ").Append(baseClr);
            }

            builder.AppendLine();
            builder.AppendLine("    {");
            foreach (var member in members)
            {
                foreach (var attribute in MemberAttributes(member))
                {
                    builder.Append("        [").Append(attribute.ToAttribute()).AppendLine("]");
                }

                // The schema says whether the member can be null; a member it says must be there is required. A
                // reference type that can be null is annotated, as the nullable form of a value type is.
                var propType = member.Type.IsNullableValueType || member.IsNillable ? member.Type.Name + "?" : member.Type.Name;

                builder.Append("        public ").Append(member.IsRequired ? "required " : "").Append(propType).Append(' ').Append(Naming.Identifier(member.ClrName)).Append(" { get; set; }");
                if (member.Xsd is { Initializer.Length: > 0 } details)
                {
                    builder.Append(" = ").Append(details.Initializer).Append(';');
                }

                builder.AppendLine();
                builder.AppendLine();
            }

            builder.AppendLine("    }");
            builder.AppendLine();
            builder.AppendLine("}");
            return builder.ToString();
        }

        /// <summary>
        /// Returns the mapping attributes of a member, which are written on its property and into the metadata.
        /// </summary>
        /// <param name="member">The member.</param>
        /// <returns>The attributes, in the order they are written.</returns>
        internal static List<XsdAttributeSyntax> MemberAttributes(MemberSpec member)
        {
            var attributes = new List<XsdAttributeSyntax>();
            var elementNamespace = member.Xsd is { IsUnqualified: true } ? "" : member.NamespaceUri.Length > 0 ? member.NamespaceUri : null;
            if (member.IsExtensionData)
            {
                attributes.Add(new XsdAttributeSyntax("XmlExtensionData"));
            }
            else if (member.IsMixed)
            {
                attributes.Add(new XsdAttributeSyntax("XmlMixed"));
            }
            else if (member.IsAttribute)
            {
                attributes.Add(new XsdAttributeSyntax("XmlAttribute").Argument(member.LocalName).Namespace(elementNamespace));
            }
            else if (member.IsText)
            {
                attributes.Add(new XsdAttributeSyntax("XmlText"));
            }
            else if (member.Xsd is { Choices: { } choices })
            {
                foreach (var choice in choices)
                {
                    attributes.Add(new XsdAttributeSyntax("XmlElement", choice.ClrTypeName).Argument(choice.Name).Namespace(choice.Namespace));
                }
            }
            else if (member.IsCollection && member.IsWrapped)
            {
                attributes.Add(new XsdAttributeSyntax("XmlArray").Argument(member.LocalName).Namespace(elementNamespace).NeverNil(member.NeverNil));
                // The parser makes a wrapped list in one place (BindParticle), and gives it the details of its schema.
                attributes.Add(new XsdAttributeSyntax("XmlArrayItem").Argument(member.ItemLocalName).Namespace(member.Xsd!.ItemNamespace));
            }
            else if (member.LocalName != member.ClrName || elementNamespace is not null || member.NeverNil)
            {
                attributes.Add(new XsdAttributeSyntax("XmlElement").Argument(member.LocalName).Namespace(elementNamespace).NeverNil(member.NeverNil));
            }

            if (member.IgnoreCondition is MemberIgnoreCondition.WhenWritingNull)
            {
                var ignore = new XsdAttributeSyntax("XmlIgnore");
                ignore.Properties.Add(new KeyValuePair<string, string>(AttributeArgumentNames.Condition,"XmlIgnoreCondition.WhenWritingNull"));
                attributes.Add(ignore);
            }

            return attributes;
        }

        /// <summary>
        /// Emits an enum from XSD enumerations.
        /// </summary>
        /// <param name="ns">The namespace.</param>
        /// <param name="enumName">The enum name.</param>
        /// <param name="declaration">The simple type the values are enumerated in.</param>
        /// <param name="values">The values.</param>
        /// <param name="bind">The bind context.</param>
        /// <returns>The C# source.</returns>
        internal static string EmitEnum(string ns, string enumName, XElement declaration, List<string> values, XsdBindContext bind)
        {
            var builder = new System.Text.StringBuilder();
            builder.AppendLine("// <auto-generated/>");
            builder.AppendLine("using CloudNimble.Text.Xml.Serialization;");
            builder.AppendLine();
            builder.AppendLine("namespace " + ns);
            builder.AppendLine("{");
            builder.AppendLine();
            builder.Append("    public enum ").Append(enumName);
            builder.AppendLine();
            builder.AppendLine("    {");
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                var ident = Sanitize(value);
                if (!used.Add(ident))
                {
                    bind.Report(XmlDiagnosticDescriptors.GeneratedNameCollision, declaration, enumName + "." + ident);
                    continue;
                }

                if (ident != value)
                {
                    // The value is not a C# identifier, so the member carries the value the document holds.
                    builder.Append("        [XmlPropertyName(\"").Append(ContextEmitter.Escape(value)).AppendLine("\")]");
                }

                builder.Append("        ").Append(Naming.Identifier(ident)).AppendLine(",");
            }

            builder.AppendLine("    }");
            builder.AppendLine();
            builder.AppendLine("}");
            return builder.ToString();
        }

        /// <summary>
        /// Escapes text for an XML documentation comment, whose lines are the lines of the text.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>
        /// The text as XML content, in which a line feed is the only character that ends a line of C#. The caller
        /// writes each line after <c>///</c>.
        /// </returns>
        /// <remarks>
        /// C# also ends a line at a carriage return, U+0085, U+2028 and U+2029 (C# specification, Line terminators),
        /// which XML 1.0 allows in text and does not treat as line breaks. Written as they are, the rest of the line
        /// would be code and the comment would not be closed, so each is written as a character reference and the
        /// documentation comment holds the same character.
        /// </remarks>
        internal static string EscapeXmlDoc(string text)
        {
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                .Replace("\r", "&#xD;").Replace("\x0085", "&#x85;").Replace("\x2028", "&#x2028;").Replace("\x2029", "&#x2029;");
        }

        #endregion

    }

}
