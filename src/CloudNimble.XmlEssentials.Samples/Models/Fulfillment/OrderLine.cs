namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// One line of a <see cref="PurchaseOrder"/>.
    /// </summary>
    public sealed class OrderLine
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the stock-keeping unit of the product.
        /// </summary>
        public string? Sku { get; set; }

        /// <summary>
        /// Gets or sets the description of the product.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the number of units ordered.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the price of one unit.
        /// </summary>
        public decimal UnitPrice { get; set; }

        #endregion

    }

}
