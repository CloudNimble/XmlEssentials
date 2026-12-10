namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A derived type that overrides the label and serializes it.
    /// </summary>
    public sealed class OverrideLabel : NamedBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a count.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public override string? Label { get; set; }

        #endregion

    }

}
