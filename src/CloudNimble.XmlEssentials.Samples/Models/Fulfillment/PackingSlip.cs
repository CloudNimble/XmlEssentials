using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// The packing slip a warehouse prints for a <see cref="PurchaseOrder"/>. <see cref="PackingSlipXmlContext"/> lists it.
    /// </summary>
    public sealed class PackingSlip
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the number of the order that is packed.
        /// </summary>
        public int OrderId { get; set; }

        /// <summary>
        /// Gets or sets the address the parcel goes to.
        /// </summary>
        public Address? ShipTo { get; set; }

        /// <summary>
        /// Gets or sets what goes in the parcel, written as repeated <c>item</c> elements.
        /// </summary>
        [XmlElement("item")]
        public List<PackingSlipItem> Items { get; set; } = [];

        #endregion

    }

}
