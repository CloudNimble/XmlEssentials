namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Seed options from <c>[XmlSourceGenerationOptions]</c>.
    /// </summary>
    /// <remarks>
    /// Each property is the attribute argument of the same name, or the runtime library's default when the attribute
    /// does not set it. The numeric ones are passed through to the generated seed as the value of their enumeration.
    /// </remarks>
    internal readonly record struct OptionsSpec
    {

        #region Fields

        /// <summary>
        /// The value of a numeric option that the options of the runtime library start with: the first member of
        /// each option enumeration, and no maximum depth. A seed with this value is not written.
        /// </summary>
        internal const int RuntimeDefault = 0;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the attribute naming policy.
        /// </summary>
        internal KnownNamingPolicy AttributeNamingPolicy { get; init; }

        /// <summary>
        /// Gets the char handling value.
        /// </summary>
        internal int CharHandling { get; init; }

        /// <summary>
        /// Gets the default collection mapping.
        /// </summary>
        internal CollectionMapping DefaultCollectionMapping { get; init; }

        /// <summary>
        /// Gets the default ignore condition.
        /// </summary>
        internal MemberIgnoreCondition DefaultIgnoreCondition { get; init; }

        /// <summary>
        /// Gets the default namespace URI.
        /// </summary>
        internal string DefaultNamespace { get; init; }

        /// <summary>
        /// Gets the default property mapping.
        /// </summary>
        internal PropertyMapping DefaultPropertyMapping { get; init; }

        /// <summary>
        /// Gets the element naming policy.
        /// </summary>
        internal KnownNamingPolicy ElementNamingPolicy { get; init; }

        /// <summary>
        /// Gets whether a byte order mark is written.
        /// </summary>
        internal bool EmitByteOrderMark { get; init; }

        /// <summary>
        /// Gets the enumeration handling value.
        /// </summary>
        internal int EnumHandling { get; init; }

        /// <summary>
        /// Gets whether a seed was specified.
        /// </summary>
        internal bool HasSeed { get; init; }

        /// <summary>
        /// Gets whether read-only fields are ignored.
        /// </summary>
        internal bool IgnoreReadOnlyFields { get; init; }

        /// <summary>
        /// Gets whether read-only properties are ignored.
        /// </summary>
        internal bool IgnoreReadOnlyProperties { get; init; }

        /// <summary>
        /// Gets whether public fields are included.
        /// </summary>
        internal bool IncludeFields { get; init; }

        /// <summary>
        /// Gets the maximum depth, where <see cref="RuntimeDefault"/> is the default of the options.
        /// </summary>
        internal int MaxDepth { get; init; }

        /// <summary>
        /// Gets the member order value.
        /// </summary>
        internal int MemberOrder { get; init; }

        /// <summary>
        /// Gets whether the XML declaration is omitted.
        /// </summary>
        internal bool OmitXmlDeclaration { get; init; }

        /// <summary>
        /// Gets the object creation handling value.
        /// </summary>
        internal int PreferredObjectCreationHandling { get; init; }

        /// <summary>
        /// Gets whether names are matched without regard to ASCII case when reading.
        /// </summary>
        internal bool PropertyNameCaseInsensitive { get; init; }

        /// <summary>
        /// Gets the property naming policy.
        /// </summary>
        internal KnownNamingPolicy PropertyNamingPolicy { get; init; }

        /// <summary>
        /// Gets whether a null for a member annotated non-nullable is refused.
        /// </summary>
        internal bool RespectNullableAnnotations { get; init; }

        /// <summary>
        /// Gets the unknown type handling value.
        /// </summary>
        internal int UnknownTypeHandling { get; init; }

        /// <summary>
        /// Gets the UTC offset handling value.
        /// </summary>
        internal int UtcOffsetHandling { get; init; }

        /// <summary>
        /// Gets whether output is indented.
        /// </summary>
        internal bool WriteIndented { get; init; }

        /// <summary>
        /// Gets the XML version value.
        /// </summary>
        internal int XmlVersion { get; init; }

        #endregion

        #region Constructors

        /// <summary>
        /// Creates options with no seed: every option at the runtime library's default.
        /// </summary>
        public OptionsSpec()
        {
            DefaultNamespace = "";
        }

        #endregion

    }

}
