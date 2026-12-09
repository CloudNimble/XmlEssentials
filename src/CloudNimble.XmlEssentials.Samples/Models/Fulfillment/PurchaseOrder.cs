using System;
using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// A purchase order, in the shape of <c>artifacts/orders/purchase-order.xml</c>. <see cref="OrdersXmlContext"/> lists it.
    /// </summary>
    /// <remarks>
    /// The properties are declared in the order their elements appear in the file, because that is the order the serializer writes them.
    /// </remarks>
    public sealed class PurchaseOrder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the order number.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer who placed the order.
        /// </summary>
        public string? Customer { get; set; }

        /// <summary>
        /// Gets or sets the day the order was placed.
        /// </summary>
        public DateOnly Placed { get; set; }

        /// <summary>
        /// Gets or sets the address the order ships to.
        /// </summary>
        public Address? ShipTo { get; set; }

        /// <summary>
        /// Gets or sets the lines of the order, written as repeated <c>Line</c> elements.
        /// </summary>
        [XmlElement("Line")]
        public List<OrderLine> Lines { get; set; } = [];

        #endregion

    }

}
