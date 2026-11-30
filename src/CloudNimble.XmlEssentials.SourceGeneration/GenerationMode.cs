using System;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// What is generated for a type, with the values of <c>XmlSourceGenerationMode</c>.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so the values are repeated here and must match it. A
    /// value the enumeration does not name, such as <c>Metadata | Serialization</c>, is kept as it was given.
    /// </remarks>
    [Flags]
    internal enum GenerationMode
    {

        /// <summary>
        /// Both type metadata and the write fast path.
        /// </summary>
        Default = 0,

        /// <summary>
        /// Type metadata only.
        /// </summary>
        Metadata = 1,

        /// <summary>
        /// The write fast path only.
        /// </summary>
        Serialization = 2,

    }

}
