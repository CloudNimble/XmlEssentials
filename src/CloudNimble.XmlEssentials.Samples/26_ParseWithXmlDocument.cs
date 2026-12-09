using System.IO;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 26: parses files, request bodies, and uploads into the read-only <see cref="XmlDocument"/>, and parses one
    /// element at a time out of a larger document.
    /// </summary>
    public static class ParseWithXmlDocument
    {

        #region Public Methods

        /// <summary>
        /// Parses a settings file and reads two settings from it.
        /// </summary>
        /// <param name="path">The path of a settings file, such as <c>artifacts/config/appsettings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            using XmlDocument settings = XmlDocument.Parse(File.ReadAllBytes(path));
            XmlElement values = settings.RootElement.GetChild("Values");

            output.WriteLine($"Theme: {values.GetChild("Theme").GetString()}");
            output.WriteLine($"Page size: {values.GetChild("PageSize").GetInt32()}");
        }

        /// <summary>
        /// Parses a telemetry upload from an HTTP request body without blocking a thread, and reports what it holds.
        /// </summary>
        /// <param name="body">The request body.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <returns>A task that completes when the body has been parsed.</returns>
        public static async Task ReadRequestBody(Stream body, TextWriter output)
        {
            using XmlDocument upload = await XmlDocument.ParseAsync(body);
            XmlElement readings = upload.RootElement;
            int received = 0;
            int missing = 0;

            foreach (XmlElement reading in readings.EnumerateChildren())
            {
                if (reading.ValueKind is XmlValueKind.Nil)
                {
                    missing++;
                }
                else if (reading.ValueKind is XmlValueKind.Element)
                {
                    received++;
                }
            }

            output.WriteLine($"{readings.GetAttribute("site").GetString()}: {received} readings, {missing} missing");
        }

        /// <summary>
        /// Accepts an upload only when it is a well-formed document within limits suited to input from outside, without
        /// catching an exception.
        /// </summary>
        /// <param name="path">The path of the uploaded file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void AcceptUpload(string path, TextWriter output)
        {
            var limits = new XmlDocumentOptions { MaxDepth = 16, MaxDocumentByteCount = 1024 * 1024 };

            if (!XmlDocument.TryParse(File.ReadAllBytes(path), limits, out XmlDocument? upload))
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}");
                return;
            }

            using (upload)
            {
                output.WriteLine($"Accepted {Path.GetFileName(path)}: a {upload.RootElement.LocalName}");
            }
        }

        /// <summary>
        /// Reads a feed with a <see cref="Utf8XmlReader"/> and parses each item into a small document of its own, so that
        /// only one item is in memory as a tree at a time.
        /// </summary>
        /// <param name="path">The path of an RSS feed, such as <c>artifacts/feeds/release-notes.rss</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ParseEachItem(string path, TextWriter output)
        {
            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement || !reader.LocalNameEquals("item"u8))
                {
                    continue;
                }

                using XmlDocument item = XmlDocument.ParseValue(ref reader);
                if (item.RootElement.GetChild("category").GetString() == "Fixes")
                {
                    output.WriteLine(item.RootElement.GetChild("title").GetString());
                }
            }
        }

        #endregion

    }

}
