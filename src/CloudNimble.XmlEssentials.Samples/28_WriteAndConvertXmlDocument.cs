using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using CloudNimble.XmlEssentials.Samples.Models.Orders;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 28: writes a parsed <see cref="XmlDocument"/>, or one element of it, back out, and turns an element into an
    /// object or a tree you can change.
    /// </summary>
    public static class WriteAndConvertXmlDocument
    {

        #region Public Methods

        /// <summary>
        /// Saves the payload of a SOAP response, without its envelope, to a file of its own.
        /// </summary>
        /// <param name="responsePath">The path of a SOAP response, such as <c>artifacts/soap/order-status-response.xml</c>.</param>
        /// <param name="payloadPath">The path of the file to create.</param>
        public static void Run(string responsePath, string payloadPath)
        {
            var dropIndentation = new XmlDocumentOptions { WhitespaceHandling = XmlWhitespaceHandling.Insignificant };

            using XmlDocument response = XmlDocument.Parse(File.ReadAllBytes(responsePath), dropIndentation);
            XmlElement result = response.RootElement.GetChild("Body", KnownNamespaces.Soap11["soap"]).GetChild("GetOrderStatusResponse");

            using FileStream file = File.Create(payloadPath);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });
            result.GetChild("OrderStatus").WriteTo(writer);
        }

        /// <summary>
        /// Deserializes the payload of a SOAP response into an <see cref="OrderStatus"/>, straight from the parsed element.
        /// </summary>
        /// <param name="responsePath">The path of a SOAP response, such as <c>artifacts/soap/order-status-response.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadPayload(string responsePath, TextWriter output)
        {
            using XmlDocument response = XmlDocument.Parse(File.ReadAllBytes(responsePath));
            XmlElement result = response.RootElement.GetChild("Body", KnownNamespaces.Soap11["soap"]).GetChild("GetOrderStatusResponse");

            OrderStatus? status = XmlSerializer.Deserialize<OrderStatus>(result.GetChild("OrderStatus"));
            output.WriteLine(status is null
                ? "The service has no such order"
                : $"Order {status.OrderId} is {status.State}, tracking number {status.TrackingNumber}");
        }

        /// <summary>
        /// Rewrites a file without the line breaks and indentation between its elements, to make it smaller to store or send.
        /// </summary>
        /// <param name="path">The path of the file to rewrite, such as a copy of <c>artifacts/orders/purchase-order.xml</c>.</param>
        public static void Minify(string path)
        {
            var dropIndentation = new XmlDocumentOptions { WhitespaceHandling = XmlWhitespaceHandling.Insignificant };
            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(path), dropIndentation);

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file);
            document.WriteTo(writer);
        }

        /// <summary>
        /// Copies a product out of a supplier catalog into a tree that outlives the catalog, and marks it for a sale.
        /// </summary>
        /// <param name="path">The path of a supplier catalog, such as <c>artifacts/catalog/products.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void CopyToTree(string path, TextWriter output)
        {
            XmlElementNode product;
            var dropIndentation = new XmlDocumentOptions { WhitespaceHandling = XmlWhitespaceHandling.Insignificant };

            using (XmlDocument catalog = XmlDocument.Parse(File.ReadAllBytes(path), dropIndentation))
            {
                product = (XmlElementNode)catalog.RootElement.GetChild("product").CloneNode();
            }

            product.SetAttribute("sale-price", "44.95");
            output.WriteLine(product.ToString());
        }

        #endregion

    }

}
