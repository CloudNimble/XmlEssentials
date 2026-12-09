namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// The reply a service sends when it accepts a <see cref="PurchaseOrder"/>. <see cref="OrdersXmlContext"/> lists it.
    /// </summary>
    public sealed class OrderAcknowledgement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the number of the order that was accepted.
        /// </summary>
        public int OrderId { get; set; }

        /// <summary>
        /// Gets or sets the number of lines accepted.
        /// </summary>
        public int Lines { get; set; }

        /// <summary>
        /// Gets or sets the total of the order.
        /// </summary>
        public decimal Total { get; set; }

        #endregion

    }

}
