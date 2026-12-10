using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A derived type that hides and ignores the title, so the base member is not serialized either.
    /// </summary>
    public sealed class HiddenIgnoredTitle : TitledBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a count.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// Gets or sets the title, which hides the base member and is ignored.
        /// </summary>
        [XmlIgnore]
        public new string? Title { get; set; }

        #endregion

    }

}
