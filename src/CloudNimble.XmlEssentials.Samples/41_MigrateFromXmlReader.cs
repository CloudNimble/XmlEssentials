using System;
using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 41: the <see cref="Utf8XmlReader"/> code that replaces <c>System.Xml.XmlReader</c> code.
    /// </summary>
    public static class MigrateFromXmlReader
    {

        #region Public Methods

        /// <summary>
        /// Reads a stock export from a stream and lists the items to reorder: names in a namespace, attributes, typed values,
        /// and a subtree the code skips.
        /// </summary>
        /// <param name="body">The stream that holds the export, such as <c>artifacts/catalog/inventory.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(Stream body, TextWriter output)
        {
            using var buffer = new MemoryStream();
            body.CopyTo(buffer);

            var dataOnly = new XmlReaderOptions
            {
                CommentHandling = XmlCommentHandling.Skip,
                WhitespaceHandling = XmlWhitespaceHandling.Insignificant,
            };

            var reader = new Utf8XmlReader(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), dataOnly);
            string? sku = null;
            bool discontinued = false;

            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement || !reader.NamespaceUriEquals("urn:contoso:inventory"u8))
                {
                    continue;
                }

                if (reader.LocalNameEquals("Item"u8))
                {
                    while (reader.MoveToNextAttribute())
                    {
                        if (reader.LocalNameEquals("sku"u8))
                        {
                            sku = reader.GetString();
                        }
                        else if (reader.LocalNameEquals("discontinued"u8))
                        {
                            discontinued = reader.GetBoolean();
                        }
                    }

                    reader.MoveToElement();
                }
                else if (reader.LocalNameEquals("OnHand"u8))
                {
                    reader.Read();
                    int onHand = reader.GetInt32();
                    if (onHand < 10 && !discontinued)
                    {
                        output.WriteLine($"Reorder {sku}: {onHand} on hand");
                    }
                }
                else if (reader.LocalNameEquals("History"u8))
                {
                    reader.Skip();
                }
            }
        }

        #endregion

    }

}
