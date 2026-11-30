using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Members that every document has, whose value may be nil: an element with <c>minOccurs="1"</c> and
    /// <c>nillable="true"</c>.
    /// </summary>
    public sealed class NillableRequiredShipment
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value-type member that must be present and may be nil.
        /// </summary>
        [XmlElement(IsNullable = true)]
        public required int? Count { get; set; }

        /// <summary>
        /// Gets or sets a reference-type member that must be present and may be nil.
        /// </summary>
        [XmlElement(IsNullable = true)]
        public required string? Shipped { get; set; }

        #endregion

    }

}
