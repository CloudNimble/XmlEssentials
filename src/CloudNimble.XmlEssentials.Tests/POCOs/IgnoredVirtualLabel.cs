using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A derived type that ignores the virtual label, so the base member is not serialized either.
    /// </summary>
    public sealed class IgnoredVirtualLabel : NamedBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a count.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// Gets or sets the label, which is ignored.
        /// </summary>
        [XmlIgnore]
        public override string? Label { get; set; }

        #endregion

    }

}
