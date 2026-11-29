namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// How a scalar member with no mapping attribute is written, with the values of <c>XmlPropertyMapping</c>.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so the values are repeated here and must match it.
    /// </remarks>
    internal enum PropertyMapping
    {

        /// <summary>
        /// As a child element.
        /// </summary>
        Element = 0,

        /// <summary>
        /// As an attribute.
        /// </summary>
        Attribute = 1,

    }

}
