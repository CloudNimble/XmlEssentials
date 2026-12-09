using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 21: checks an uploaded file with <see cref="Utf8XmlReader"/> and points at the line that is wrong, and reads
    /// processing instructions and CDATA sections.
    /// </summary>
    public static class ReadMarkupAndHandleErrors
    {

        #region Public Methods

        /// <summary>
        /// Checks that an uploaded file is well-formed XML within limits suited to input from outside, and reports the line and
        /// column of the first error.
        /// </summary>
        /// <param name="path">The path of the uploaded file, such as <c>artifacts/orders/purchase-order-mismatched-tag.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            var limits = new XmlReaderOptions { MaxDepth = 16, MaxDocumentByteCount = 1024 * 1024 };
            int elements = 0;

            try
            {
                var reader = new Utf8XmlReader(File.ReadAllBytes(path), limits);
                while (reader.Read())
                {
                    if (reader.TokenType is XmlTokenType.StartElement)
                    {
                        elements++;
                    }
                }
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}, line {ex.LineNumber}, column {ex.LinePosition}: {ex.Message}");
                return;
            }

            output.WriteLine($"Accepted {Path.GetFileName(path)}: {elements} elements");
        }

        /// <summary>
        /// Reads the stylesheet a feed asks for and the HTML of each post, which the feed keeps in CDATA sections.
        /// </summary>
        /// <param name="path">The path of an RSS feed, such as <c>artifacts/feeds/engineering-blog.rss</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadMarkup(string path, TextWriter output)
        {
            string? title = null;

            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case XmlTokenType.ProcessingInstruction when reader.LocalNameEquals("xml-stylesheet"u8):
                        output.WriteLine($"Stylesheet: {reader.GetString()}");
                        break;

                    case XmlTokenType.StartElement when reader.LocalNameEquals("title"u8):
                        reader.Read();
                        title = reader.GetString();
                        break;

                    case XmlTokenType.CData:
                        output.WriteLine($"{title}: {reader.ValueSpan.Length:N0} bytes of HTML");
                        break;
                }
            }
        }

        #endregion

    }

}
