using System;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Advanced
{

    /// <summary>
    /// A supplier's invoice, in the shape of <c>artifacts/billing/supplier-invoice.xml</c>: a <see cref="Money"/> element and
    /// two dates, one of them an attribute. Its elements are written in the supplier's order.
    /// </summary>
    public sealed class Invoice
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the day the invoice is due, written as an element.
        /// </summary>
        public DateOnly Due { get; set; }

        /// <summary>
        /// Gets or sets the day the invoice was issued, written as an attribute.
        /// </summary>
        [XmlAttribute]
        public DateOnly Issued { get; set; }

        /// <summary>
        /// Gets or sets the invoice number, written first, as the supplier writes it.
        /// </summary>
        [XmlPropertyOrder(-2)]
        public string? Number { get; set; }

        /// <summary>
        /// Gets or sets the name of the supplier that sent the invoice, written second.
        /// </summary>
        [XmlPropertyOrder(-1)]
        public string? Supplier { get; set; }

        /// <summary>
        /// Gets or sets the invoice total.
        /// </summary>
        public Money Total { get; set; }

        #endregion

    }

}
