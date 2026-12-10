using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that must be present and is never nil, whose own ignore condition would leave a null out.
    /// </summary>
    public sealed class SkippedRequiredNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlElement(IsNullable = false)]
        [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull)]
        public required string Value { get; set; }

        #endregion

    }

}
