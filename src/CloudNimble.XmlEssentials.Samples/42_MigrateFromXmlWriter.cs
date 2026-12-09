using System.Buffers;
using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 42: the <see cref="Utf8XmlWriter"/> code that replaces <c>System.Xml.XmlWriter</c> code.
    /// </summary>
    public static class MigrateFromXmlWriter
    {

        #region Public Methods

        /// <summary>
        /// Writes the shop's price list to a file: a namespace, attributes, typed values, and a CDATA section.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void Run(string path)
        {
            const string ns = "urn:contoso:inventory";
            (string Sku, string Name, decimal Price, bool InStock, string Notes)[] items =
            [
                ("KB-101", "Wireless keyboard", 49.95m, true, "<b>Ships in 2 days</b>"),
                ("DK-310", "USB-C dock & charger", 129.99m, false, "<i>Back in April</i>"),
            ];

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("inv", "PriceList", ns);
            foreach ((string sku, string name, decimal price, bool inStock, string notes) in items)
            {
                writer.WriteStartElement("inv", "Item", ns);
                writer.WriteAttributeString("sku", sku);
                writer.WriteElementString("Name", ns, name);

                writer.WriteStartElement("Price", ns);
                writer.WriteNumberValue(price);
                writer.WriteEndElement();

                writer.WriteStartElement("InStock", ns);
                writer.WriteBooleanValue(inStock);
                writer.WriteEndElement();

                writer.WriteStartElement("Notes", ns);
                writer.WriteCData(notes);
                writer.WriteEndElement();
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }

        /// <summary>
        /// Writes one item, with no XML declaration, to a response body that the host hands over as an
        /// <see cref="IBufferWriter{T}"/>.
        /// </summary>
        /// <param name="body">The response body.</param>
        public static void WriteResponseBody(IBufferWriter<byte> body)
        {
            using var writer = new Utf8XmlWriter(body, new XmlWriterOptions { OmitXmlDeclaration = true });

            writer.WriteStartElement("Item");
            writer.WriteAttributeString("sku", "KB-101");
            writer.WriteStringValue("Wireless keyboard");
            writer.WriteEndElement();
        }

        #endregion

    }

}
