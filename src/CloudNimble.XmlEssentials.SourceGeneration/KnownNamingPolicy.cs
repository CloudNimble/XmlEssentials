namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// A naming policy a context's options name, with the values of <c>XmlKnownNamingPolicy</c>.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so the values are repeated here and must match it.
    /// </remarks>
    internal enum KnownNamingPolicy
    {

        /// <summary>
        /// No policy: names are used as they are declared.
        /// </summary>
        Unspecified = 0,

        /// <summary>
        /// <c>camelCase</c>.
        /// </summary>
        CamelCase = 1,

        /// <summary>
        /// <c>snake_case</c>.
        /// </summary>
        SnakeCaseLower = 2,

        /// <summary>
        /// <c>SNAKE_CASE</c>.
        /// </summary>
        SnakeCaseUpper = 3,

        /// <summary>
        /// <c>kebab-case</c>.
        /// </summary>
        KebabCaseLower = 4,

        /// <summary>
        /// <c>KEBAB-CASE</c>.
        /// </summary>
        KebabCaseUpper = 5,

        /// <summary>
        /// <c>PascalCase</c>.
        /// </summary>
        PascalCase = 6,

    }

}
