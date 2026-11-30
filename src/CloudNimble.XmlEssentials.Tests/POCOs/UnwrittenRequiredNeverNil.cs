using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that must be present and is never nil, and that is never written.
    /// </summary>
    public sealed class UnwrittenRequiredNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlElement(IsNullable = false)]
        [XmlIgnore(Condition = XmlIgnoreCondition.WhenWriting)]
        public required string Value { get; set; }

        #endregion

    }

}
