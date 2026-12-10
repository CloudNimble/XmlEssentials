namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// How <see cref="XmlNamingPolicy.ToSeparated"/> cases the letters of each word.
    /// </summary>
    internal enum XmlWordCasing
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
