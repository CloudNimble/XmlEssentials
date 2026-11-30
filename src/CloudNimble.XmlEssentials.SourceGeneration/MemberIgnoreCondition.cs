namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// When a member is left out, with the values of <c>XmlIgnoreCondition</c> and one value of the generator's own.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so the values are repeated here and must match it.
    /// </remarks>
    internal enum MemberIgnoreCondition
    {

        /// <summary>
        /// The member has no <c>[XmlIgnore]</c>, so it follows <c>DefaultIgnoreCondition</c>, which the write fast
        /// path reads from the options when it runs. The runtime library has no such value.
        /// </summary>
        FromOptions = -1,

        /// <summary>
        /// <c>XmlIgnoreCondition.Never</c>.
        /// </summary>
        Never = 0,

        /// <summary>
        /// <c>XmlIgnoreCondition.Always</c>.
        /// </summary>
        Always = 1,

        /// <summary>
        /// <c>XmlIgnoreCondition.WhenWritingDefault</c>.
        /// </summary>
        WhenWritingDefault = 2,

        /// <summary>
        /// <c>XmlIgnoreCondition.WhenWritingNull</c>.
        /// </summary>
        WhenWritingNull = 3,

        /// <summary>
        /// <c>XmlIgnoreCondition.WhenWriting</c>.
        /// </summary>
        WhenWriting = 4,

        /// <summary>
        /// <c>XmlIgnoreCondition.WhenReading</c>.
        /// </summary>
        WhenReading = 5,

        /// <summary>
        /// <c>XmlIgnoreCondition.WhenWritingNullReference</c>, which a member's own condition never keeps: it is
        /// resolved for the member's type (see <see cref="SymbolHelpers.IgnoreCondition"/>).
        /// </summary>
        WhenWritingNullReference = 6,

    }

}
