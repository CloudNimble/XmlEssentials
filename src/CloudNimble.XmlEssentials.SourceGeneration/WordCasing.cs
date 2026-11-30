namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// How <see cref="Naming.ToSeparated"/> cases the letters of each word, as the runtime library's <c>XmlWordCasing</c> does.
    /// </summary>
    internal enum WordCasing
    {

        /// <summary>
        /// Every letter is lowercase.
        /// </summary>
        Lower,

        /// <summary>
        /// Every letter is uppercase.
        /// </summary>
        Upper,

        /// <summary>
        /// The first letter of each word is uppercase and the others are lowercase.
        /// </summary>
        Pascal,

    }

}
