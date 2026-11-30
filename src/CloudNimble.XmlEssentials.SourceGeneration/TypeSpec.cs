namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// A type in a generated context's closure.
    /// </summary>
    /// <param name="ClrTypeName">The fully qualified CLR type name.</param>
    /// <param name="PropertyName">The generated <c>XmlTypeInfo&lt;T&gt;</c> property name.</param>
    /// <param name="Kind">What the type is.</param>
    /// <param name="IsValueType">Whether the type is a value type.</param>
    /// <param name="IsNillable">Whether a null value is nillable.</param>
    /// <param name="EmitSerialization">Whether the write fast path is emitted for the type.</param>
    /// <param name="Members">The members in write order.</param>
    /// <remarks>
    /// The spec holds facts, and <see cref="ContextEmitter"/> writes the code from them. Its equality is the one the
    /// compiler generates for a record, over every property, which is what lets the generator skip a context whose
    /// types have not changed.
    /// </remarks>
    internal readonly record struct TypeSpec(
        string ClrTypeName,
        string PropertyName,
        TypeSpecKind Kind,
        bool IsValueType,
        bool IsNillable,
        bool EmitSerialization,
        EquatableArray<MemberSpec> Members)
    {

        #region Properties

        /// <summary>
        /// Gets whether the type info is created from metadata, which every mode but serialization-only does.
        /// </summary>
        internal bool EmitMetadata => Metadata is not null && Mode != GenerationMode.Serialization;

        /// <summary>
        /// Gets how the type info is created when the type has no <see cref="Metadata"/>.
        /// </summary>
        internal TypeInfoFactory Factory { get; init; }

        /// <summary>
        /// Gets the type arguments <see cref="Factory"/> takes besides the type itself: the element type of a
        /// collection or an array, the key and value types of a dictionary, or the underlying type of a nullable value.
        /// Empty for the others.
        /// </summary>
        internal EquatableArray<string> FactoryArguments { get; init; }

        /// <summary>
        /// Gets whether the write fast path can write the type: it is an object type with nothing the fast path
        /// leaves to the runtime library.
        /// </summary>
        internal bool FastPath { get; init; }

        /// <summary>
        /// Gets the code that creates the type info of an object type from metadata, or null for any other type.
        /// </summary>
        internal ObjectMetadata? Metadata { get; init; }

        /// <summary>
        /// Gets the generation mode of the type.
        /// </summary>
        internal GenerationMode Mode { get; init; }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the same type spec under another generation mode.
        /// </summary>
        /// <param name="mode">The mode.</param>
        /// <returns>The spec, with the write fast path on or off as the mode says.</returns>
        internal TypeSpec WithMode(GenerationMode mode)
        {
            return this with { EmitSerialization = FastPath && mode != GenerationMode.Metadata, Mode = mode };
        }

        #endregion

    }

}
