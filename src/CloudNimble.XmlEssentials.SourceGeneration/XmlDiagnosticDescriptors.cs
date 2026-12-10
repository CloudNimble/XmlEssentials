using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Diagnostics emitted by <see cref="SerializerGenerator"/>, <see cref="XsdGenerator"/>, <see cref="NillableAnnotationAnalyzer"/>, <see cref="MemberPlacementAnalyzer"/>, <see cref="RequiredMemberAnalyzer"/> and <see cref="RootNamespaceAnalyzer"/>.
    /// </summary>
    /// <remarks>
    /// Each id lies in a sub-band of its band, and its category is the band's (<see cref="XmlDiagnosticCategories"/>).
    /// A diagnostic is filed by its cause: an input that is wrong is reported in the band of that input, whatever it
    /// would do to the output. A message says what is wrong, on what, and the one thing to change. A descriptor whose
    /// message varies has the format <c>{0}</c>, and each of its messages is an <see cref="XsdMessage"/> of
    /// <see cref="XsdMessages"/>. A new id is the next unused number of its sub-band in the register of
    /// <c>spec/29-diagnostic-ids.md</c>.
    /// </remarks>
    internal static class XmlDiagnosticDescriptors
    {

        #region Fields

        /// <summary>
        /// XMLESS0100: the annotated type is not a partial class that inherits <c>XmlSerializerContext</c>.
        /// </summary>
        internal static readonly DiagnosticDescriptor ContextMustBePartial = new(
            id: "XMLESS0100",
            title: "Context is not a partial XmlSerializerContext",
            messageFormat: "'{0}' is not a partial class that inherits XmlSerializerContext. Declare it as one.",
            category: XmlDiagnosticCategories.Context,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS1000: the type itself cannot be serialized: a pointer, <c>IntPtr</c>, <c>UIntPtr</c>, or an open generic type.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnsupportedType = new(
            id: "XMLESS1000",
            title: "Unsupported type",
            messageFormat: "'{0}' cannot be serialized. Replace it with a supported type.",
            category: XmlDiagnosticCategories.TypeShape,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS1100: more than one constructor can bind the members.
        /// </summary>
        internal static readonly DiagnosticDescriptor AmbiguousConstructors = new(
            id: "XMLESS1100",
            title: "Ambiguous constructors",
            messageFormat: "'{0}' has more than one constructor that can bind its members. Mark only one with [XmlConstructor].",
            category: XmlDiagnosticCategories.TypeShape,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS1101: a class has no <c>[XmlConstructor]</c>, no public constructor, and no parameterless constructor the
        /// generated code may call.
        /// </summary>
        internal static readonly DiagnosticDescriptor NoCallableConstructor = new(
            id: "XMLESS1101",
            title: "No callable constructor",
            messageFormat: "'{0}' has no public constructor. Mark a constructor with [XmlConstructor].",
            category: XmlDiagnosticCategories.TypeShape,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS1102: a parameter of the constructor the object is created through fills no member and has no default
        /// value. The first argument names the type, the second the parameter.
        /// </summary>
        internal static readonly DiagnosticDescriptor ConstructorParameterFillsNoMember = new(
            id: "XMLESS1102",
            title: "Constructor parameter fills no member",
            messageFormat: "Constructor parameter '{1}' of '{0}' is not a serialized member. Give it a default value.",
            category: XmlDiagnosticCategories.TypeShape,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2000: a complex type is mapped as an XML attribute.
        /// </summary>
        internal static readonly DiagnosticDescriptor ComplexTypeAsAttribute = new(
            id: "XMLESS2000",
            title: "Complex type mapped as an attribute",
            messageFormat: "'{0}.{1}' has a complex type and is mapped as an XML attribute. Map it with [XmlElement].",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2001: a complex type is mapped as the text of an element.
        /// </summary>
        internal static readonly DiagnosticDescriptor ComplexTypeAsText = new(
            id: "XMLESS2001",
            title: "Complex type mapped as text",
            messageFormat: "'{0}.{1}' has a complex type and is mapped as XML text. Map it with [XmlElement].",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2002: more than one simple-content member.
        /// </summary>
        internal static readonly DiagnosticDescriptor MultipleTextMembers = new(
            id: "XMLESS2002",
            title: "More than one text member",
            messageFormat: "'{0}' maps more than one member to its text. Keep [XmlText] and [XmlCData] on one member.",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2003: two attributes of a member put it in different places in the document, which the serializer
        /// refuses. The second and third arguments name the attributes, the earlier placement first.
        /// </summary>
        internal static readonly DiagnosticDescriptor ConflictingPlacement = new(
            id: "XMLESS2003",
            title: "Member mapped to two places",
            messageFormat: "'{0}' has both [{1}] and [{2}]. Remove [{2}].",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2100: a required member is marked as never read, with <c>WhenReading</c> or <c>Always</c>, which the
        /// serializer refuses when the type is first used. <see cref="RequiredMemberAnalyzer"/> reports a property on
        /// every type in the compilation; <see cref="SerializerGenerator"/> reports a field of a type a context binds
        /// with fields included.
        /// </summary>
        internal static readonly DiagnosticDescriptor RequiredMemberNeverRead = new(
            id: "XMLESS2100",
            title: "Required member is never read",
            messageFormat: "'{0}' is required and has XmlIgnoreCondition.{1}. Remove [XmlIgnore].",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2200: a member whose type cannot be null sets <c>IsNullable</c> to <see langword="true"/>. Only an element
        /// attribute can: <c>XmlArrayAttribute</c> counts only on a collection, which can always hold null.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableTypeCannotBeNull = new(
            id: "XMLESS2200",
            title: "Nillable member cannot hold null",
            messageFormat: "'{0}' sets XmlElementAttribute.IsNullable to true, and its type '{1}' cannot be null. Declare it as '{1}?'.",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2201: the <c>IsNullable</c> of <c>XmlElementAttribute</c> or <c>XmlArrayAttribute</c> is never read, or says
        /// what the member already does. The first argument names the attribute, the third the reason.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableHasNoEffect = new(
            id: "XMLESS2201",
            title: "IsNullable has no effect",
            messageFormat: "{0}.IsNullable on '{1}' has no effect because {2}. Remove IsNullable.",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2202: <c>IsNullable = false</c> on a member whose ignore condition is <c>Never</c>, which asks for a null
        /// to be written and for it never to be nil. The first argument names the attribute.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableConflictsWithIgnore = new(
            id: "XMLESS2202",
            title: "IsNullable conflicts with the ignore condition",
            messageFormat: "{0}.IsNullable is false on '{1}', and its ignore condition is XmlIgnoreCondition.Never. Remove IsNullable.",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS2203: the element attributes of a member set <c>IsNullable</c> to both values. A member has one
        /// <c>XmlArrayAttribute</c>, and none beside an element attribute, so a wrapper cannot disagree.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableDisagrees = new(
            id: "XMLESS2203",
            title: "Element attributes disagree about IsNullable",
            messageFormat: "'{0}' sets XmlElementAttribute.IsNullable to both true and false. Set the same value on each.",
            category: XmlDiagnosticCategories.MemberMapping,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS3000: a mapped name is not a valid XML Name.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidXmlName = new(
            id: "XMLESS3000",
            title: "Invalid XML name",
            messageFormat: "The XML name '{0}' of '{1}' is not valid. Set a valid name with [XmlPropertyName].",
            category: XmlDiagnosticCategories.Naming,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS3001: an attribute member is mapped to a name that declares a namespace, <c>xmlns</c> or a name in the
        /// <c>xmlns</c> namespace.
        /// </summary>
        internal static readonly DiagnosticDescriptor NamespaceDeclarationName = new(
            id: "XMLESS3001",
            title: "Attribute name declares a namespace",
            messageFormat: "The attribute name '{0}' of '{1}' declares a namespace. Set another name with [XmlAttribute].",
            category: XmlDiagnosticCategories.Naming,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS3100: <c>[XmlRoot]</c> sets both <c>Namespace</c> and <c>InheritNamespace</c>, which the serializer refuses.
        /// </summary>
        internal static readonly DiagnosticDescriptor RootNamespaceAndInheritNamespace = new(
            id: "XMLESS3100",
            title: "XmlRoot sets Namespace and InheritNamespace",
            messageFormat: "'{0}' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace.",
            category: XmlDiagnosticCategories.Naming,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS3101: <c>[XmlRoot]</c> sets <c>InheritNamespace</c> on a type with no base class, which the serializer refuses.
        /// </summary>
        internal static readonly DiagnosticDescriptor InheritNamespaceWithoutBaseClass = new(
            id: "XMLESS3101",
            title: "XmlRoot inherits a namespace without a base class",
            messageFormat: "'{0}' sets XmlRootAttribute.InheritNamespace and has no base class. Remove InheritNamespace.",
            category: XmlDiagnosticCategories.Naming,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS4000: BCL XmlInclude, or our XmlInclude on a type.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseXmlDerivedType = new(
            id: "XMLESS4000",
            title: "XmlInclude instead of XmlDerivedType",
            messageFormat: "'{0}' uses XmlIncludeAttribute. Replace it with [XmlDerivedType].",
            category: XmlDiagnosticCategories.Polymorphism,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS8000: a schema file cannot be read or is not a schema, has a DTD, or an include or import of it cannot
        /// be resolved. Each message is an <see cref="XsdMessage"/>.
        /// </summary>
        internal static readonly DiagnosticDescriptor SchemaResolution = new(
            id: "XMLESS8000",
            title: "Schema file cannot be used",
            messageFormat: "{0}",
            category: XmlDiagnosticCategories.XsdInput,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS8100: a name the schema declares or refers to is not a valid XML name.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidSchemaName = new(
            id: "XMLESS8100",
            title: "Invalid XML name in a schema",
            messageFormat: "The schema name '{0}' is not a valid XML name. Rename it.",
            category: XmlDiagnosticCategories.XsdInput,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS8101: the schema has a construct XML Schema does not allow, which is left out. Each message is an
        /// <see cref="XsdMessage"/>.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidSchemaConstruct = new(
            id: "XMLESS8101",
            title: "Invalid schema construct",
            messageFormat: "{0}",
            category: XmlDiagnosticCategories.XsdInput,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS8102: the schema defines two complex types of one name. The first is generated.
        /// </summary>
        internal static readonly DiagnosticDescriptor DuplicateSchemaType = new(
            id: "XMLESS8102",
            title: "Complex type defined twice",
            messageFormat: "The complex type '{0}' is defined more than once. Remove one definition.",
            category: XmlDiagnosticCategories.XsdInput,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS9000: two valid schema components produce one generated C# name.
        /// </summary>
        internal static readonly DiagnosticDescriptor GeneratedNameCollision = new(
            id: "XMLESS9000",
            title: "Generated name collision",
            messageFormat: "The generated C# name '{0}' is used more than once. Rename one of the schema components that produce it.",
            category: XmlDiagnosticCategories.XsdOutput,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS9100: a valid schema allows something the generated types cannot read or write as it describes. Each
        /// message is an <see cref="XsdMessage"/>.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnmappedSchemaConstruct = new(
            id: "XMLESS9100",
            title: "Schema not mapped exactly",
            messageFormat: "{0}",
            category: XmlDiagnosticCategories.XsdOutput,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS9200: a valid schema says something the generated types do not act on, and the documents they read and
        /// write stay the same. Each message is an <see cref="XsdMessage"/>.
        /// </summary>
        internal static readonly DiagnosticDescriptor SchemaConstructNotActedOn = new(
            id: "XMLESS9200",
            title: "Construct not acted on",
            messageFormat: "{0}",
            category: XmlDiagnosticCategories.XsdOutput,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true);

        #endregion

    }

}
