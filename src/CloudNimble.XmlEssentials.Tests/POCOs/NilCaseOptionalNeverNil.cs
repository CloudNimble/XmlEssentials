using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that may be absent and is never nil: <c>minOccurs="0"</c> and no <c>nillable</c>.
    /// </summary>
    public sealed class NilCaseOptionalNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public string? Value { get; set; }

        #endregion

    }

}
