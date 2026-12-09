namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// One product on a <see cref="PackingSlip"/>.
    /// </summary>
    public sealed class PackingSlipItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the stock-keeping unit of the product.
        /// </summary>
        public string? Sku { get; set; }

        /// <summary>
        /// Gets or sets the number of units to pack.
        /// </summary>
        public int Quantity { get; set; }

        #endregion

    }

}
