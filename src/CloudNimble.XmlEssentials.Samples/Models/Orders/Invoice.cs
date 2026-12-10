using System;

namespace CloudNimble.XmlEssentials.Samples.Models.Orders
{

    /// <summary>
    /// An invoice, in the shape of <c>artifacts/orders/invoice-1042.xml</c>.
    /// </summary>
    /// <remarks>
    /// The type is a record, so printing it shows every value it holds.
    /// </remarks>
    public sealed record Invoice
    {

        #region Public Properties

        /// <summary>
        /// Gets or initializes the invoice number.
        /// </summary>
        public string? Number { get; init; }

        /// <summary>
        /// Gets or initializes the number of the order the invoice bills.
        /// </summary>
        public int Order { get; init; }

        /// <summary>
        /// Gets or initializes the day the invoice was issued.
        /// </summary>
        public DateOnly Issued { get; init; }

        /// <summary>
        /// Gets or initializes the day payment is due.
        /// </summary>
        public DateOnly Due { get; init; }

        /// <summary>
        /// Gets or initializes the name of the customer billed.
        /// </summary>
        public string? BillTo { get; init; }

        /// <summary>
        /// Gets or initializes the amount due.
        /// </summary>
        public decimal Amount { get; init; }

        /// <summary>
        /// Gets or initializes the ISO 4217 code of the currency of <see cref="Amount"/>.
        /// </summary>
        public string? Currency { get; init; }

        #endregion

    }

}
