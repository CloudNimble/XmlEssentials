using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 4: parses a file once and looks up values in it with <see cref="XmlDocument"/>.
    /// </summary>
    public static class QueryWithXmlDocument
    {

        #region Public Methods

        /// <summary>
        /// Parses a purchase order file and looks up where it ships and how many of each product it holds.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            using XmlDocument document = XmlDocument.Parse(file);
            XmlElement order = document.RootElement;

            output.WriteLine($"Order {order.GetChild("Id").GetInt32()} ships to {order.GetChild("ShipTo").GetChild("City").GetString()}");

            foreach (XmlElement child in order.EnumerateChildren())
            {
                if (child.ValueKind is XmlValueKind.Element && child.LocalName == "Line")
                {
                    output.WriteLine($"  {child.GetChild("Sku").GetString()}: {child.GetChild("Quantity").GetInt32()}");
                }
            }
        }

        #endregion

    }

}
