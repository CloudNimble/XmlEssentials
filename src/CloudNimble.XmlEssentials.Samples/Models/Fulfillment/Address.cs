namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// A shipping address.
    /// </summary>
    public sealed class Address
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the street and number.
        /// </summary>
        public string? Street { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state or region code.
        /// </summary>
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        public string? PostalCode { get; set; }

        #endregion

    }

}
