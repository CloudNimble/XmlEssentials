using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 24: writes a SOAP request with its namespaces, and an RSS feed with a stylesheet, a comment, and CDATA
    /// sections, with <see cref="Utf8XmlWriter"/>.
    /// </summary>
    public static class WriteNamespacesAndMarkup
    {

        #region Public Methods

        /// <summary>
        /// Writes a SOAP request for the status of an order to a request body.
        /// </summary>
        /// <param name="body">The request body, such as the content stream of an HTTP request.</param>
        /// <param name="orderId">The number of the order.</param>
        public static void Run(Stream body, int orderId)
        {
            string soap = KnownNamespaces.Soap11["soap"];

            using var writer = new Utf8XmlWriter(body, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("soap", "Envelope", soap);
            writer.WriteStartElement("Body", soap);
            writer.WriteStartElement("GetOrderStatus", "urn:contoso:orders:v1");
            writer.WriteElementNumber("OrderId", orderId);
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        /// <summary>
        /// Publishes blog posts as an RSS feed, with the HTML of each post in a CDATA section.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void WriteFeed(string path)
        {
            string atom = KnownNamespaces.Rss["atom"];
            (string Title, string Link, string Html)[] posts =
            [
                ("Barcode scanning on every Android phone", "https://engineering.contoso.example/posts/barcode-scanning", "<p>Scan EAN-13 & Code 128 barcodes with the camera.</p>"),
                ("Searching 100,000 bins in under 200 ms", "https://engineering.contoso.example/posts/faster-search", "<p>Search now uses an index of bin labels & SKUs.</p>"),
            ];

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteProcessingInstruction("xml-stylesheet", "href=\"/feed.xsl\" type=\"text/xsl\"");
            writer.WriteStartElement("rss");
            writer.WriteAttributeString("version", "2.0");
            writer.WriteNamespaceDeclaration("atom", atom);

            writer.WriteStartElement("channel");
            writer.WriteElementString("title", "Contoso Engineering");
            writer.WriteStartElement("link", atom);
            writer.WriteAttributeString("href", "https://engineering.contoso.example/feed.rss");
            writer.WriteAttributeString("rel", "self");
            writer.WriteEndElement();

            writer.WriteComment(" Newest first ");
            foreach ((string title, string link, string html) in posts)
            {
                writer.WriteStartElement("item");
                writer.WriteElementString("title", title);
                writer.WriteElementString("link", link);
                writer.WriteStartElement("description");
                writer.WriteCData(html);
                writer.WriteEndElement();
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        #endregion

    }

}
