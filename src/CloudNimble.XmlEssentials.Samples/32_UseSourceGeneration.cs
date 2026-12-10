using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Fulfillment;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 32: reads and writes with source-generated contexts: one context for orders and one, with options of its
    /// own, for invoices.
    /// </summary>
    public static class UseSourceGeneration
    {

        #region Fields

        /// <summary>
        /// The billing context, created once from the options invoices are written with and kept for every call.
        /// </summary>
        private static readonly BillingXmlContext s_billing = new(new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" });

        #endregion

        #region Public Methods

        /// <summary>
        /// Reads a purchase order with the <c>XmlTypeInfo&lt;PurchaseOrder&gt;</c> property of the context and prints its lines and total.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize(file, OrdersXmlContext.Default.PurchaseOrder)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}");
            foreach (OrderLine line in order.Lines)
            {
                output.WriteLine($"  {line.Quantity} x {line.Description} at {line.UnitPrice}");
            }

            output.WriteLine($"Total: {order.Lines.Sum(line => line.Quantity * line.UnitPrice)}");
        }

        /// <summary>
        /// Reads a purchase order with one context and writes its invoice with another, whose options indent the file.
        /// </summary>
        /// <param name="orderPath">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="invoicePath">The path of the invoice file to write.</param>
        /// <exception cref="InvalidDataException">The order file holds a nil order.</exception>
        public static void WriteInvoice(string orderPath, string invoicePath)
        {
            PurchaseOrder order = XmlSerializer.Deserialize(File.ReadAllBytes(orderPath), OrdersXmlContext.Default.PurchaseOrder)
                ?? throw new InvalidDataException("The file holds a nil order.");

            var invoice = new Invoice
            {
                Number = $"INV-{order.Id}",
                OrderId = order.Id,
                BillTo = order.Customer,
                Issued = order.Placed,
                Due = order.Placed.AddDays(30),
                Amount = order.Lines.Sum(line => line.Quantity * line.UnitPrice),
            };

            using FileStream file = File.Create(invoicePath);
            XmlSerializer.Serialize(file, invoice, s_billing.Invoice);
        }

        #endregion

    }

}
