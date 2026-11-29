using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Members that a document may leave out, and that have a value when present: an element with
    /// <c>minOccurs="0"</c> that is not nillable.
    /// </summary>
    public sealed class NonNillableOptionalOrder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a reference-type member that may be absent and is never nil.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public string? Discount { get; set; }

        /// <summary>
        /// Gets or sets a value-type member that may be absent and is never nil.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public int? Quantity { get; set; }

        #endregion

    }

}
