namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// How a collection member with no mapping attribute is written, with the values of <c>XmlCollectionMapping</c>.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so the values are repeated here and must match it.
    /// </remarks>
    internal enum CollectionMapping
    {

        /// <summary>
        /// One element per item, with no element around them.
        /// </summary>
        Unwrapped = 0,

        /// <summary>
        /// The items inside an element named after the member.
        /// </summary>
        Wrapped = 1,

    }

}
