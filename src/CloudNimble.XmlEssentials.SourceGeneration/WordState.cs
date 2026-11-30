namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// What <see cref="Naming.ToSeparated"/> read last, which decides whether the next letter starts a word.
    /// </summary>
    internal enum WordState
    {

        /// <summary>
        /// Nothing yet, or a character that is not a letter, a digit or a space.
        /// </summary>
        NotStarted,

        /// <summary>
        /// An uppercase letter.
        /// </summary>
        UppercaseLetter,

        /// <summary>
        /// A lowercase letter or a decimal digit.
        /// </summary>
        LowercaseLetterOrDigit,

        /// <summary>
        /// A space after a word.
        /// </summary>
        SpaceSeparator,

    }

}
