using System;
using System.IO;
using System.Text;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 20: reads names, attributes, typed values, and namespaces from a file one token at a time with <see cref="Utf8XmlReader"/>.
    /// </summary>
    public static class ReadTokensAndValues
    {

        #region Public Methods

        /// <summary>
        /// Reads a telemetry export in one pass and reports how many readings it holds and which one was the hottest.
        /// </summary>
        /// <param name="path">The path of a telemetry export, such as <c>artifacts/telemetry/boiler-readings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="XmlException">The export is not well formed, for example because it was cut off.</exception>
        public static void Run(string path, TextWriter output)
        {
            int readings = 0;
            int missing = 0;
            double hottest = double.MinValue;
            DateTimeOffset time = default;
            DateTimeOffset hottestTime = default;

            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement)
                {
                    continue;
                }

                if (reader.LocalNameEquals("Reading"u8) && reader.GetNil())
                {
                    missing++;
                }
                else if (reader.LocalNameEquals("Time"u8))
                {
                    reader.Read();
                    time = reader.GetDateTimeOffset();
                }
                else if (reader.LocalNameEquals("Celsius"u8))
                {
                    reader.Read();
                    readings++;
                    double celsius = reader.GetDouble();
                    if (celsius > hottest)
                    {
                        hottest = celsius;
                        hottestTime = time;
                    }
                }
            }

            output.WriteLine($"{readings} readings, {missing} missing");
            output.WriteLine($"Hottest: {hottest} C at {hottestTime:HH:mm}");
        }

        /// <summary>
        /// Looks up the price of one product in a supplier catalog, skipping every other product and stopping as soon as it has the price.
        /// </summary>
        /// <param name="path">The path of a supplier catalog, such as <c>artifacts/catalog/products.xml</c>.</param>
        /// <param name="sku">The stock-keeping unit of the product to look up, such as <c>MN-340</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void FindPrice(string path, string sku, TextWriter output)
        {
            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement)
                {
                    continue;
                }

                if (reader.LocalNameEquals("product"u8))
                {
                    bool wanted = false;
                    while (reader.MoveToNextAttribute())
                    {
                        if (reader.LocalNameEquals("sku"u8))
                        {
                            wanted = reader.ValueTextEquals(sku);
                        }
                    }

                    if (!wanted)
                    {
                        reader.MoveToElement();
                        reader.Skip();
                    }
                }
                else if (reader.LocalNameEquals("unit-price"u8))
                {
                    reader.Read();
                    output.WriteLine($"{sku} costs {reader.GetDecimal()}");
                    return;
                }
            }

            output.WriteLine($"{sku} is not in the catalog");
        }

        /// <summary>
        /// Reads the state of an order from a SOAP response, matching elements by their namespace rather than by a prefix.
        /// </summary>
        /// <param name="path">The path of a SOAP response, such as <c>artifacts/soap/order-status-response.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadOrderStatus(string path, TextWriter output)
        {
            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement || !reader.NamespaceUriEquals("urn:contoso:orders:v1"u8))
                {
                    continue;
                }

                if (reader.LocalNameEquals("OrderStatus"u8) && reader.GetNil())
                {
                    output.WriteLine("The service has no such order");
                }
                else if (reader.LocalNameEquals("State"u8) || reader.LocalNameEquals("TrackingNumber"u8))
                {
                    string name = Encoding.UTF8.GetString(reader.LocalNameSpan);
                    reader.Read();
                    output.WriteLine($"{name}: {reader.GetString()}");
                }
            }
        }

        #endregion

    }

}
