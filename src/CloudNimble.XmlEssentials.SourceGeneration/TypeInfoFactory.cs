namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The <c>XmlMetadataServices</c> method a context creates the type info of a type with, when the type has no
    /// metadata of its own.
    /// </summary>
    /// <remarks>
    /// An object type with metadata is created from it, by the method the context generates for it. Every other type
    /// names its type arguments here, in <see cref="TypeSpec.FactoryArguments"/>, so that no generic type is closed at
    /// run time, which Native AOT cannot do.
    /// </remarks>
    internal enum TypeInfoFactory
    {

        /// <summary>
        /// <c>CreateBuiltInInfo&lt;T&gt;</c>: a type the runtime library has a converter for, such as an integer or a string.
        /// </summary>
        BuiltIn,

        /// <summary>
        /// <c>CreateEnumInfo&lt;T&gt;</c>: an enumeration.
        /// </summary>
        Enumeration,

        /// <summary>
        /// <c>CreateCollectionInfo&lt;T, TElement&gt;</c>: a collection that is not an array. The argument is the element type.
        /// </summary>
        Collection,

        /// <summary>
        /// <c>CreateArrayInfo&lt;TElement&gt;</c>: an array. The argument is the element type.
        /// </summary>
        Array,

        /// <summary>
        /// <c>CreateDictionaryInfo&lt;T, TKey, TValue&gt;</c>: a dictionary. The arguments are the key and the value types.
        /// </summary>
        Dictionary,

        /// <summary>
        /// <c>CreateNullableInfo&lt;T&gt;</c>: the nullable form of an enumeration or a struct. The argument is the underlying type.
        /// </summary>
        Nullable,

    }

}
