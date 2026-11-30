using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Diagnostics emitted by <see cref="SerializerGenerator"/>, <see cref="XsdGenerator"/>, <see cref="NillableAnnotationAnalyzer"/>, <see cref="MemberPlacementAnalyzer"/> and <see cref="RequiredMemberAnalyzer"/>.
    /// </summary>
    internal static class XmlDiagnosticDescriptors
    {

        #region Fields

        /// <summary>
        /// XMLESS001: the annotated type is not a partial class that inherits <c>XmlSerializerContext</c>.
        /// </summary>
        internal static readonly DiagnosticDescriptor ContextMustBePartial = new(
            id: "XMLESS001",
            title: "XmlSerializerContext must be a partial class",
            messageFormat: "'{0}' must be a partial class that inherits XmlSerializerContext",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS002: the type cannot be serialized.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnsupportedType = new(
            id: "XMLESS002",
            title: "Unsupported type",
            messageFormat: "The type '{0}' cannot be serialized by XmlEssentials",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS003: a complex type is mapped as an XML attribute.
        /// </summary>
        internal static readonly DiagnosticDescriptor ComplexTypeAsAttribute = new(
            id: "XMLESS003",
            title: "Complex types cannot be attributes",
            messageFormat: "Member '{0}.{1}' is mapped as an XML attribute",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS004: more than one simple-content member.
        /// </summary>
        internal static readonly DiagnosticDescriptor MultipleTextMembers = new(
            id: "XMLESS004",
            title: "Multiple text members",
            messageFormat: "The type '{0}' has more than one [XmlText] or [XmlCData]",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS005: more than one bindable constructor.
        /// </summary>
        internal static readonly DiagnosticDescriptor AmbiguousConstructors = new(
            id: "XMLESS005",
            title: "Ambiguous constructors",
            messageFormat: "The type '{0}' has more than one constructor that can bind its members",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS006: a mapped name is not a valid XML Name.
        /// </summary>
        internal static readonly DiagnosticDescriptor InvalidXmlName = new(
            id: "XMLESS006",
            title: "Invalid XML name",
            messageFormat: "The XML name '{0}' on '{1}' is not a valid XML Name",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS007: BCL XmlInclude or our XmlInclude on a type.
        /// </summary>
        internal static readonly DiagnosticDescriptor UseXmlDerivedType = new(
            id: "XMLESS007",
            title: "Use [XmlDerivedType]",
            messageFormat: "The type '{0}' uses XmlIncludeAttribute; use [XmlDerivedType] for known derived types",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS010: include/import is not an AdditionalFile, or the schema contains a DTD.
        /// </summary>
        internal static readonly DiagnosticDescriptor SchemaResolution = new(
            id: "XMLESS010",
            title: "Schema include or DTD is not allowed",
            messageFormat: "{0}",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS011: unsupported schema construct.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnsupportedSchemaConstruct = new(
            id: "XMLESS011",
            title: "Unsupported schema construct",
            messageFormat: "{0}",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS012: generated C# name collision.
        /// </summary>
        internal static readonly DiagnosticDescriptor GeneratedNameCollision = new(
            id: "XMLESS012",
            title: "Generated name collision",
            messageFormat: "The generated C# name '{0}' is used more than once",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS013: generated member XML name is invalid.
        /// </summary>
        internal static readonly DiagnosticDescriptor GeneratedInvalidXmlName = new(
            id: "XMLESS013",
            title: "Invalid generated XML name",
            messageFormat: "The XML name '{0}' is not a valid XML Name",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS015: a complex type is mapped as the text of an element.
        /// </summary>
        internal static readonly DiagnosticDescriptor ComplexTypeAsText = new(
            id: "XMLESS015",
            title: "Complex types cannot be text",
            messageFormat: "Member '{0}.{1}' is mapped as XML text, and its type is not a single value",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS018: the schema allows something the generated types cannot read or write.
        /// </summary>
        internal static readonly DiagnosticDescriptor UnmappedSchemaConstruct = new(
            id: "XMLESS018",
            title: "Schema construct is not mapped",
            messageFormat: "{0}",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS017: a required member is marked as never read, with <c>WhenReading</c> or <c>Always</c>, which the
        /// serializer refuses when the type is first used. <see cref="RequiredMemberAnalyzer"/> reports a property on
        /// every type in the compilation; <see cref="SerializerGenerator"/> reports a field of a type a context binds
        /// with fields included.
        /// </summary>
        internal static readonly DiagnosticDescriptor RequiredMemberNeverRead = new(
            id: "XMLESS017",
            title: "Required member is never read",
            messageFormat: "'{0}' is required, and its ignore condition is XmlIgnoreCondition.{1}, so it would never be read",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS019: a member whose type cannot be null sets <c>IsNullable</c> to <see langword="true"/>. Only an element
        /// attribute can: <c>XmlArrayAttribute</c> counts only on a collection, which can always hold null.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableTypeCannotBeNull = new(
            id: "XMLESS019",
            title: "A nillable member must be able to hold null",
            messageFormat: "'{0}' sets XmlElementAttribute.IsNullable to true, and its type '{1}' cannot be null",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS020: the <c>IsNullable</c> of <c>XmlElementAttribute</c> or <c>XmlArrayAttribute</c> is never read, or says
        /// what the member already does. The first argument names the attribute.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableHasNoEffect = new(
            id: "XMLESS020",
            title: "IsNullable has no effect",
            messageFormat: "{0}.IsNullable on '{1}' has no effect, because {2}",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS021: the <c>IsNullable</c> of <c>XmlElementAttribute</c> or <c>XmlArrayAttribute</c> and the rest of the
        /// member ask for different things when a null is written. The first argument names the attribute.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableConflictsWithIgnore = new(
            id: "XMLESS021",
            title: "IsNullable conflicts with how the member is written",
            messageFormat: "{0}.IsNullable on '{1}' conflicts with how the member is written: {2}",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS022: the element attributes of a member set <c>IsNullable</c> to both values. A member has one
        /// <c>XmlArrayAttribute</c>, and none beside an element attribute, so a wrapper cannot disagree.
        /// </summary>
        internal static readonly DiagnosticDescriptor NillableDisagrees = new(
            id: "XMLESS022",
            title: "Element attributes disagree about IsNullable",
            messageFormat: "'{0}' sets XmlElementAttribute.IsNullable to both true and false",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        /// <summary>
        /// XMLESS023: two attributes of a member put it in different places in the document, which the serializer
        /// refuses.
        /// </summary>
        internal static readonly DiagnosticDescriptor ConflictingPlacement = new(
            id: "XMLESS023",
            title: "Attributes put a member in different places",
            messageFormat: "'{0}' has both [{1}] and [{2}], which cannot be used together, and the serializer refuses the type when it is first used; keep [{1}] or [{2}]",
            category: "XmlEssentials",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        #endregion

    }

}
