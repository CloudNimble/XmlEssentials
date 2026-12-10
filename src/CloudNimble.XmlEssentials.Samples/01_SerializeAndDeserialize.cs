using System;
using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Orders;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 1: reads an XML file into objects and writes objects as XML with <see cref="XmlSerializer"/>.
    /// </summary>
    public static class SerializeAndDeserialize
    {

        #region Public Methods

        /// <summary>
        /// Reads a purchase order file into a <see cref="PurchaseOrder"/> and prints its lines and total.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}");
            foreach (OrderLine line in order.Lines)
            {
                output.WriteLine($"  {line.Quantity} x {line.Description} at {line.UnitPrice}");
            }

            output.WriteLine($"Total: {order.Lines.Sum(line => line.Quantity * line.UnitPrice)}");
        }

        /// <summary>
        /// Writes a new <see cref="PurchaseOrder"/> as XML.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Write(TextWriter output)
        {
            var reorder = new PurchaseOrder
            {
                Id = 1046,
                Customer = "Contoso Pharmacy",
                Placed = new DateOnly(2026, 4, 1),
                ShipTo = new Address { Street = "4100 Harbor Way", City = "Seattle", Region = "WA", PostalCode = "98134" },
                Lines = [new OrderLine { Sku = "CB-005", Description = "HDMI cable, 2 m", Quantity = 12, UnitPrice = 8.75m }],
            };

            string xml = XmlSerializer.Serialize(reorder);
            output.WriteLine(xml);
        }

        #endregion

    }

}
