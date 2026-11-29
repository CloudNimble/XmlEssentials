namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// What a type in a generated context's closure is, which decides what is generated for it.
    /// </summary>
    /// <remarks>
    /// The runtime library has no counterpart: the kind is the generator's own. <see cref="TypeGraphWalker.KindOf"/>
    /// finds one of the first five for a symbol; <see cref="RuntimeListed"/> is given only to a type the walker or the
    /// XSD generator lists so that the context answers for it.
    /// </remarks>
    internal enum TypeSpecKind
    {

        /// <summary>
        /// An object type, whose members are bound and whose metadata and write fast path are generated.
        /// </summary>
        Object = 0,

        /// <summary>
        /// A scalar: a type the runtime library reads and writes as one text value.
        /// </summary>
        Scalar = 1,

        /// <summary>
        /// A collection or a dictionary.
        /// </summary>
        Collection = 2,

        /// <summary>
        /// An enumeration.
        /// </summary>
        Enumeration = 3,

        /// <summary>
        /// A type the runtime library reads and writes whatever a context lists: <see cref="object"/>, a type that
        /// holds XML, or a type with its own converter.
        /// </summary>
        RuntimeOwned = 4,

        /// <summary>
        /// A type the runtime library reads and writes, listed with the expression that creates its type info so
        /// that the context answers for it without reflection. It gets a private property, not a public one.
        /// </summary>
        RuntimeListed = 5,

    }

}
