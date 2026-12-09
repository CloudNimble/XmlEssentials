using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 2: walks a UTF-8 file one token at a time with <see cref="Utf8XmlReader"/>.
    /// </summary>
    public static class ReadWithUtf8XmlReader
    {

        #region Public Methods

        /// <summary>
        /// Totals a purchase order file in one pass, without creating an object for the order or its lines.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            byte[] utf8 = File.ReadAllBytes(path);
            int lines = 0;
            int quantity = 0;
            decimal total = 0;

            var reader = new Utf8XmlReader(utf8);
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement)
                {
                    continue;
                }

                if (reader.LocalNameEquals("Id"u8))
                {
                    reader.Read();
                    output.WriteLine($"Order {reader.GetInt32()}");
                }
                else if (reader.LocalNameEquals("Line"u8))
                {
                    lines++;
                }
                else if (reader.LocalNameEquals("Quantity"u8))
                {
                    reader.Read();
                    quantity = reader.GetInt32();
                }
                else if (reader.LocalNameEquals("UnitPrice"u8))
                {
                    reader.Read();
                    total += quantity * reader.GetDecimal();
                }
            }

            output.WriteLine($"{lines} lines, total {total}");
        }

        #endregion

    }

}
