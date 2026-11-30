namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// One intercepted <c>XmlSerializer</c> call site.
    /// </summary>
    /// <param name="Version">The interceptable location version.</param>
    /// <param name="Data">The interceptable location data.</param>
    /// <param name="IsDeserialize">Whether the call is <c>Deserialize</c>.</param>
    /// <param name="ValueTypeName">The fully qualified CLR type name of the value.</param>
    /// <param name="InputModifier">The modifier of the first parameter of the intercepted method: <c>ref </c>, or an empty string.</param>
    /// <param name="InputTypeName">
    /// The fully qualified type of the first parameter of the intercepted method: the value for <c>Serialize</c>, the
    /// input for <c>Deserialize</c>.
    /// </param>
    /// <param name="ReturnTypeName">The fully qualified return type of the intercepted method, with its nullable annotation.</param>
    /// <remarks>
    /// A call site is collected before any context is matched to it, so <see cref="ContextTypeName"/> and
    /// <see cref="PropertyName"/> are empty until it is.
    /// </remarks>
    internal readonly record struct InterceptorSpec(
        int Version,
        string Data,
        bool IsDeserialize,
        string ValueTypeName,
        string InputModifier,
        string InputTypeName,
        string ReturnTypeName)
    {

        #region Properties

        /// <summary>
        /// Gets the generated context type's fully qualified name, or empty before a context is matched.
        /// </summary>
        internal string ContextTypeName { get; init; } = "";

        /// <summary>
        /// Gets the type-info property name on the context, or empty before a context is matched.
        /// </summary>
        internal string PropertyName { get; init; } = "";

        #endregion

    }

}
