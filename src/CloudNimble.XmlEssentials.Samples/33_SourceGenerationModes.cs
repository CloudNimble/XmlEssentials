using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Fulfillment;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 33: reads with a context in the default mode and writes with a context in
    /// <see cref="XmlSourceGenerationMode.Serialization"/> mode, which only writes.
    /// </summary>
    public static class SourceGenerationModes
    {

        #region Public Methods

        /// <summary>
        /// Reads a purchase order and sends the warehouse a packing slip for it, written by a context that only writes.
        /// </summary>
        /// <param name="orderPath">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="body">The body of the request to the warehouse system.</param>
        /// <exception cref="InvalidDataException">The order file holds a nil order.</exception>
        public static void Run(string orderPath, Stream body)
        {
            PurchaseOrder order = XmlSerializer.Deserialize(File.ReadAllBytes(orderPath), OrdersXmlContext.Default.PurchaseOrder)
                ?? throw new InvalidDataException("The file holds a nil order.");

            var slip = new PackingSlip
            {
                OrderId = order.Id,
                ShipTo = order.ShipTo,
                Items = [.. order.Lines.Select(line => new PackingSlipItem { Sku = line.Sku, Quantity = line.Quantity })],
            };

            XmlSerializer.Serialize(body, slip, PackingSlipXmlContext.Default.PackingSlip);
        }

        /// <summary>
        /// Describes the order format a partner must send, from the contract of the default-mode context.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DescribeOrderFormat(TextWriter output)
        {
            XmlTypeInfo<PurchaseOrder> contract = OrdersXmlContext.Default.PurchaseOrder;

            output.WriteLine($"<{contract.RootName.LocalName}> holds:");
            foreach (XmlPropertyInfo property in contract.Properties)
            {
                output.WriteLine($"  <{property.Name.LocalName}> {property.PropertyType.Name}");
            }
        }

        #endregion

    }

}
