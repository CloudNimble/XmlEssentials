namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Every message of the schema diagnostics whose message varies: <c>XMLESS8000</c>, <c>XMLESS8101</c>,
    /// <c>XMLESS9100</c> and <c>XMLESS9200</c>.
    /// </summary>
    /// <remarks>
    /// A message says what is wrong and where, then the one thing to change (<c>spec/29-diagnostic-ids.md</c>,
    /// Messages). A message of <c>XMLESS9100</c> or <c>XMLESS9200</c> is about a schema that is valid, which the
    /// developer has no reason to change, so it states what the generated types do and stops there.
    /// </remarks>
    internal static class XsdMessages
    {

        #region Fields

        /// <summary>
        /// A named attribute group that a reference names is not in the schema. The arguments are its name and the
        /// declaration that refers to it.
        /// </summary>
        internal static readonly XsdMessage AttributeGroupNotInSchema = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The attribute group '{0}' that '{1}' refers to is not in the schema. Define an attribute group named '{0}'.");

        /// <summary>
        /// A global attribute that a <c>ref</c> names is not in the schema. The argument is its name.
        /// </summary>
        internal static readonly XsdMessage AttributeNotInSchema = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The attribute '{0}' that a ref names is not in the schema. Declare a global attribute named '{0}'.");

        /// <summary>
        /// The base of complex content is not a complex type of the schema. The arguments are the base and the
        /// declaration that derives from it.
        /// </summary>
        internal static readonly XsdMessage BaseNotComplexType = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The base type '{0}' of '{1}' is not a complex type of the schema. Name a complex type in base.");

        /// <summary>
        /// A choice whose alternatives are not single elements is generated as optional members. The argument is the
        /// declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage ChoiceAsOptionalMembers = new(
            XmlDiagnosticDescriptors.SchemaConstructNotActedOn,
            "The xs:choice in '{0}' is generated as optional members.");

        /// <summary>
        /// An extension or restriction of complex or simple content has no <c>base</c>. The arguments are its label and
        /// the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage DerivationWithoutBase = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The {0} in '{1}' has no base. Add a base attribute.");

        /// <summary>
        /// A global element that a <c>ref</c> names is not in the schema. The arguments are its name and the
        /// declaration that refers to it.
        /// </summary>
        internal static readonly XsdMessage ElementNotInSchema = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The element '{0}' that '{1}' refers to is not in the schema. Declare a global element named '{0}'.");

        /// <summary>
        /// An element of XML Schema that holds particles is written straight into a complex type, outside a compositor.
        /// The arguments are its local name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage ElementOutsideCompositor = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The xs:{0} in '{1}' is outside a compositor. Wrap it in an xs:sequence.");

        /// <summary>
        /// An element of another namespace is outside an annotation, the one place it may be. The arguments are its
        /// local name, the declaration that holds it, and its namespace.
        /// </summary>
        internal static readonly XsdMessage ForeignElement = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The element '{0}' in '{1}' is in the namespace '{2}', outside an annotation. Move it into an xs:appinfo.");

        /// <summary>
        /// A global declaration or definition has no name. The arguments are its label and the schema file.
        /// </summary>
        internal static readonly XsdMessage GlobalWithoutName = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "A global {0} in '{1}' has no name. Add a name attribute.");

        /// <summary>
        /// A named model group that a reference names is not in the schema. The arguments are its name and the
        /// declaration that refers to it.
        /// </summary>
        internal static readonly XsdMessage GroupNotInSchema = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The group '{0}' that '{1}' refers to is not in the schema. Define a group named '{0}'.");

        /// <summary>
        /// An identity constraint is somewhere other than in an element declaration. The arguments are its local name and
        /// the declaration or file that holds it.
        /// </summary>
        internal static readonly XsdMessage IdentityConstraintOutsideElement = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The xs:{0} in '{1}' is outside an element declaration. Move it into the xs:element it constrains.");

        /// <summary>
        /// The schema has an include or an import with no <c>schemaLocation</c>. The arguments are its local name and the
        /// schema file.
        /// </summary>
        internal static readonly XsdMessage IncludeWithoutLocation = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "The xs:{0} in '{1}' has no schemaLocation. Set it to the file name of an AdditionalFile.");

        /// <summary>
        /// A local element declares a substitution group, which only a global element can join. The arguments are its
        /// name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage LocalSubstitutionGroup = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The local element '{0}' in '{1}' has a substitutionGroup. Move substitutionGroup to a global element declaration.");

        /// <summary>
        /// The <c>maxOccurs</c> of a particle is not a number of occurrences. The arguments are the particle as a phrase
        /// and the value.
        /// </summary>
        internal static readonly XsdMessage MaxOccursNotNumber = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "{0} has maxOccurs '{1}', which is neither a number nor 'unbounded'. Set maxOccurs to a non-negative integer.");

        /// <summary>
        /// The <c>minOccurs</c> of a particle is greater than its <c>maxOccurs</c>. The arguments are the particle as a
        /// phrase, the minimum and the maximum.
        /// </summary>
        internal static readonly XsdMessage MinAboveMax = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "{0} has minOccurs '{1}' greater than maxOccurs '{2}'. Lower minOccurs to {2}.");

        /// <summary>
        /// The <c>minOccurs</c> of a particle is not a number. The arguments are the particle as a phrase and the value.
        /// </summary>
        internal static readonly XsdMessage MinOccursNotNumber = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "{0} has minOccurs '{1}', which is not a number. Set minOccurs to a non-negative integer.");

        /// <summary>
        /// A local element or attribute has both a name and a <c>ref</c>. The arguments are its label, its name and the
        /// declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage NameAndRef = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The {0} '{1}' in '{2}' has both a name and a ref. Remove the ref.");

        /// <summary>
        /// A local element or attribute has neither a name nor a <c>ref</c>. The arguments are its label and the
        /// declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage NameOrRefMissing = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The {0} in '{1}' has no name. Add a name attribute.");

        /// <summary>
        /// An assertion of XML Schema 1.1, which only validates, so the generated types do not act on it. The arguments
        /// are its local name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage NotActedOn = new(
            XmlDiagnosticDescriptors.SchemaConstructNotActedOn,
            "The xs:{0} in '{1}' is not acted on.");

        /// <summary>
        /// The <c>schemaLocation</c> of an include or import names no AdditionalFile. The argument is the location.
        /// </summary>
        internal static readonly XsdMessage NotAdditionalFile = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "The schemaLocation '{0}' is not an AdditionalFile. Add the schema to AdditionalFiles.");

        /// <summary>
        /// An element of XML Schema is where the content model of its parent does not allow it. The arguments are its
        /// local name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage NotAllowedHere = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The xs:{0} in '{1}' is not allowed there. Remove it.");

        /// <summary>
        /// The schema has a notation declaration, which changes no document the generated types read or write. The
        /// argument is the schema file.
        /// </summary>
        internal static readonly XsdMessage NotationNotActedOn = new(
            XmlDiagnosticDescriptors.SchemaConstructNotActedOn,
            "The xs:notation in '{0}' is not acted on.");

        /// <summary>
        /// The schema has a type that XML Schema does not define in the XML Schema namespace. The arguments are the type
        /// as written and the declaration that refers to it.
        /// </summary>
        internal static readonly XsdMessage NotBuiltInType = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The type '{0}' that '{1}' refers to is not a type of XML Schema. Name a built-in type.");

        /// <summary>
        /// A file is not an XML Schema: its document element is not <c>xs:schema</c>. The arguments are the file, the
        /// local name of its document element, that element's namespace as a phrase, and the XML Schema namespace.
        /// </summary>
        internal static readonly XsdMessage NotSchema = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "Schema '{0}' has the document element '{1}' in {2}. Make it 'schema' in '{3}'.");

        /// <summary>
        /// A file is not well-formed. The arguments are the file and what the reader says, with no final period.
        /// </summary>
        internal static readonly XsdMessage NotWellFormed = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "Schema '{0}' is not well-formed: {1}. Correct the XML.");

        /// <summary>
        /// The open content of a complex type allows elements the generated class has no member for. The argument is
        /// the declaration that has it.
        /// </summary>
        internal static readonly XsdMessage OpenContentNotRead = new(
            XmlDiagnosticDescriptors.UnmappedSchemaConstruct,
            "The xs:openContent in '{0}' is not read, so the elements it allows are not kept.");

        /// <summary>
        /// The content of an annotation, <c>xs:appinfo</c> or <c>xs:documentation</c>, is outside one. The arguments are
        /// its local name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage OutsideAnnotation = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The xs:{0} in '{1}' is outside an xs:annotation. Move it into one.");

        /// <summary>
        /// The schema redefines the components of another, which the generated types do not have. The argument is the
        /// schema file.
        /// </summary>
        internal static readonly XsdMessage RedefineNotRead = new(
            XmlDiagnosticDescriptors.UnmappedSchemaConstruct,
            "The xs:redefine in '{0}' is not read, so the components it redefines are not generated.");

        /// <summary>
        /// A group reference with no <c>ref</c>. The arguments are its label and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage ReferenceWithoutRef = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The {0} in '{1}' has no ref. Add a ref attribute.");

        /// <summary>
        /// A <c>ref</c> is a QName with nothing after its prefix. The arguments are the label of the reference, the
        /// declaration that holds it, and the value.
        /// </summary>
        internal static readonly XsdMessage RefWithoutLocalName = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The {0} in '{1}' has ref '{2}', which has no local name. Add the local name after the prefix.");

        /// <summary>
        /// The <c>schemaLocation</c> of an include or import is a URI, and schemas are not downloaded. The argument is
        /// the location.
        /// </summary>
        internal static readonly XsdMessage RemoteLocation = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "The schemaLocation '{0}' is not a local file. Point it at a copy in AdditionalFiles.");

        /// <summary>
        /// A particle that repeats is generated as one list for each element, which loses the order between them. The
        /// arguments are the local name of the particle and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage RepeatingOrderLost = new(
            XmlDiagnosticDescriptors.UnmappedSchemaConstruct,
            "The repeating xs:{0} in '{1}' is generated as one list per element, so their order is not kept.");

        /// <summary>
        /// A restriction of a named complex type is generated as a class derived from it. The arguments are the type
        /// and its base.
        /// </summary>
        internal static readonly XsdMessage RestrictionNotEnforced = new(
            XmlDiagnosticDescriptors.SchemaConstructNotActedOn,
            "'{0}' is generated as a class derived from '{1}', and what it restricts is not enforced.");

        /// <summary>
        /// A simple type restriction has both a <c>base</c> and a nested simple type. The argument is the simple type.
        /// </summary>
        internal static readonly XsdMessage RestrictionWithBaseAndSimpleType = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The restriction of the simple type '{0}' has both a base and a nested simple type. Remove the base.");

        /// <summary>
        /// A simple type restriction has neither a <c>base</c> nor a nested simple type. The argument is the simple type.
        /// </summary>
        internal static readonly XsdMessage RestrictionWithoutBase = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The restriction of the simple type '{0}' has no base. Add a base attribute.");

        /// <summary>
        /// The schema file could not be read. The argument is the file.
        /// </summary>
        internal static readonly XsdMessage SchemaUnreadable = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "Schema '{0}' could not be read. Check its path in AdditionalFiles.");

        /// <summary>
        /// The schema file has a document type declaration. The argument is the file.
        /// </summary>
        internal static readonly XsdMessage SchemaWithDtd = new(
            XmlDiagnosticDescriptors.SchemaResolution,
            "Schema '{0}' contains a DTD. Remove the DTD.");

        /// <summary>
        /// Global elements share a named complex type, whose class has one root name. The arguments are the elements,
        /// the type and the root name.
        /// </summary>
        internal static readonly XsdMessage SharedType = new(
            XmlDiagnosticDescriptors.UnmappedSchemaConstruct,
            "The elements '{0}' share the type '{1}', and its class has one root name, '{2}'.");

        /// <summary>
        /// An element of a substitution group has a type that does not derive from the type of the head. The arguments
        /// are the element, the type of the head and the head.
        /// </summary>
        internal static readonly XsdMessage SubstituteNotDerived = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The type of '{0}' does not derive from '{1}', the type of its substitution group head '{2}'. Derive it from '{1}'.");

        /// <summary>
        /// A type the schema names is not in the schema. The arguments are the type as written, the declaration that
        /// refers to it, and its local name.
        /// </summary>
        internal static readonly XsdMessage TypeNotInSchema = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The type '{0}' that '{1}' refers to is not in the schema. Define a type named '{2}'.");

        /// <summary>
        /// A type the schema names has a prefix that no namespace declaration binds. The arguments are the type as
        /// written, the declaration that refers to it, and the prefix.
        /// </summary>
        internal static readonly XsdMessage UndeclaredPrefix = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The type '{0}' that '{1}' refers to has an undeclared prefix. Declare xmlns:{2}.");

        /// <summary>
        /// An element outside an annotation is in no namespace, which is how an element whose prefix was left off reads.
        /// The arguments are its local name and the declaration that holds it.
        /// </summary>
        internal static readonly XsdMessage UnprefixedElement = new(
            XmlDiagnosticDescriptors.InvalidSchemaConstruct,
            "The element '{0}' in '{1}' is in no namespace. Give it the XML Schema prefix.");

        /// <summary>
        /// A <c>default</c> or <c>fixed</c> value is not given to the generated member. The arguments are which of the two,
        /// the value and the XML name.
        /// </summary>
        internal static readonly XsdMessage ValueConstraintNotApplied = new(
            XmlDiagnosticDescriptors.SchemaConstructNotActedOn,
            "The {0} value '{1}' of '{2}' is not applied to the generated member.");

        #endregion

    }

}
