namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// A source-generated <c>XmlSerializerContext</c>.
    /// </summary>
    /// <param name="ClrTypeName">The fully qualified context type name.</param>
    /// <param name="Name">The simple type name.</param>
    /// <param name="Namespace">The namespace, or empty for the global namespace.</param>
    /// <param name="Accessibility">The accessibility keyword (<c>public</c> or <c>internal</c>).</param>
    /// <param name="GenerationMode">The generation mode of the context.</param>
    /// <param name="Options">The options seed from <c>[XmlSourceGenerationOptions]</c>.</param>
    /// <param name="Types">The types in the closure.</param>
    /// <remarks>
    /// This is the value the generator pipeline caches. Its equality is the one the compiler generates for a record,
    /// over every property, so an unchanged context is not emitted again.
    /// </remarks>
    internal readonly record struct ContextSpec(
        string ClrTypeName,
        string Name,
        string Namespace,
        string Accessibility,
        GenerationMode GenerationMode,
        OptionsSpec Options,
        EquatableArray<TypeSpec> Types)
    {

        #region Properties

        /// <summary>
        /// Gets whether the generated class declares <c>: XmlSerializerContext</c>, which an XSD-generated context
        /// does because it has no partial class of the user's.
        /// </summary>
        internal bool EmitInheritance { get; init; }

        /// <summary>
        /// Gets the hint name for the generated file.
        /// </summary>
        internal string HintName => (string.IsNullOrEmpty(Namespace) ? Name : Namespace + "." + Name) + ".g.cs";

        #endregion

    }

}
