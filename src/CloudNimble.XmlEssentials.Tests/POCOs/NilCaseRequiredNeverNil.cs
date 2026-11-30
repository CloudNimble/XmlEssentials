using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that must be present and is never nil: <c>minOccurs="1"</c> and no <c>nillable</c>.
    /// </summary>
    public sealed class NilCaseRequiredNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public required string Value { get; set; }

        #endregion

    }

}
