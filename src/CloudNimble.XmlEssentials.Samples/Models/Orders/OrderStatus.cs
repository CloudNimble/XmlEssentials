using System;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Orders
{

    /// <summary>
    /// The status of an order, in the shape of the <c>OrderStatus</c> element in the body of <c>artifacts/soap/order-status-response.xml</c>.
    /// </summary>
    [XmlRoot("OrderStatus", Namespace = "urn:contoso:orders:v1")]
    public sealed class OrderStatus
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the order number.
        /// </summary>
        public int OrderId { get; set; }

        /// <summary>
        /// Gets or sets where the order is in fulfillment, such as <c>Shipped</c>.
        /// </summary>
        public string? State { get; set; }

        /// <summary>
        /// Gets or sets the carrier that has the order.
        /// </summary>
        public string? Carrier { get; set; }

        /// <summary>
        /// Gets or sets the carrier's tracking number.
        /// </summary>
        public string? TrackingNumber { get; set; }

        /// <summary>
        /// Gets or sets when the order left the warehouse.
        /// </summary>
        public DateTimeOffset Shipped { get; set; }

        #endregion

    }

}
