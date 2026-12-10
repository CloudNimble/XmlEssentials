using System;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// The invoice for a <see cref="PurchaseOrder"/>. <see cref="BillingXmlContext"/> lists it.
    /// </summary>
    public sealed class Invoice
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the invoice number.
        /// </summary>
        public string? Number { get; set; }

        /// <summary>
        /// Gets or sets the number of the order the invoice bills.
        /// </summary>
        public int OrderId { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer billed.
        /// </summary>
        public string? BillTo { get; set; }

        /// <summary>
        /// Gets or sets the day the invoice was issued.
        /// </summary>
        public DateOnly Issued { get; set; }

        /// <summary>
        /// Gets or sets the day payment is due.
        /// </summary>
        public DateOnly Due { get; set; }

        /// <summary>
        /// Gets or sets the amount due.
        /// </summary>
        public decimal Amount { get; set; }

        #endregion

    }

}
