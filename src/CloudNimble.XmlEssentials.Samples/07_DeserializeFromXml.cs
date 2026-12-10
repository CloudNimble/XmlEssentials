using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Orders;
using CloudNimble.XmlEssentials.Samples.Models.Telemetry;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 7: reads XML files into objects with <see cref="XmlSerializer"/>, and handles the files that don't fit.
    /// </summary>
    public static class DeserializeFromXml
    {

        #region Public Methods

        /// <summary>
        /// Reads an uploaded purchase order, and rejects a file that is not a well-formed order with a message that says why.
        /// </summary>
        /// <param name="path">The path of the uploaded file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                    ?? throw new XmlException("The order is nil.");

                output.WriteLine($"Accepted order {order.Id} from {order.Customer} with {order.Lines.Count} lines");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Walks a telemetry export with a <see cref="Utf8XmlReader"/> and deserializes each <c>Reading</c> element it finds.
        /// </summary>
        /// <param name="path">The path of a telemetry export, such as <c>artifacts/telemetry/boiler-readings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void FromReader(string path, TextWriter output)
        {
            byte[] utf8 = File.ReadAllBytes(path);
            int missing = 0;

            var reader = new Utf8XmlReader(utf8);
            while (reader.Read())
            {
                if (reader.TokenType is not XmlTokenType.StartElement || !reader.LocalNameEquals("Reading"u8))
                {
                    continue;
                }

                SensorReading? reading = XmlSerializer.Deserialize<SensorReading>(ref reader);
                if (reading is null)
                {
                    missing++;
                }
                else if (reading.Celsius > 85)
                {
                    output.WriteLine($"{reading.Time:HH:mm} {reading.Sensor} is at {reading.Celsius} C");
                }
            }

            output.WriteLine($"{missing} reading missing");
        }

        /// <summary>
        /// Parses a SOAP response and deserializes the one element of its body that the application needs.
        /// </summary>
        /// <param name="path">The path of a SOAP response, such as <c>artifacts/soap/order-status-response.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void FromDocument(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            using XmlDocument envelope = XmlDocument.Parse(file);

            XmlElement result = envelope.RootElement
                .GetChild("Body", KnownNamespaces.Soap11["soap"])
                .GetChild("GetOrderStatusResponse", "urn:contoso:orders:v1")
                .GetChild("OrderStatus", "urn:contoso:orders:v1");

            OrderStatus? status = XmlSerializer.Deserialize<OrderStatus>(result);
            output.WriteLine(status is null
                ? "The service has no such order."
                : $"Order {status.OrderId} is {status.State} with {status.Carrier}, tracking number {status.TrackingNumber}");
        }

        /// <summary>
        /// Deserializes a file into a type that is chosen at run time.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/orders/invoice-1042.xml</c>.</param>
        /// <param name="documentType">The type the file holds, such as <see cref="Invoice"/>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void RuntimeType(string path, Type documentType, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            object? document = XmlSerializer.Deserialize(file, documentType);

            output.WriteLine(document);
        }

        /// <summary>
        /// Reads an order from a partner on a newer version of the format, whose elements are out of order, with one missing and several the type doesn't have.
        /// </summary>
        /// <param name="path">The path of the order, such as <c>artifacts/orders/purchase-order-partner-v2.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void MissingAndUnknown(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer} with {order.Lines.Count} lines");
            output.WriteLine($"Placed: {order.Placed:yyyy-MM-dd}");
            output.WriteLine($"No address: {order.ShipTo is null}");
        }

        /// <summary>
        /// Accepts only an order whose every element and attribute maps to the type.
        /// </summary>
        /// <param name="path">The path of the order, such as <c>artifacts/orders/purchase-order-partner-v2.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void RejectUnknown(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { UnmappedMemberHandling = XmlUnmappedMemberHandling.Disallow };

            try
            {
                using FileStream file = File.OpenRead(path);
                XmlSerializer.Deserialize<PurchaseOrder>(file, options);
                output.WriteLine("Every element and attribute maps to the type");
            }
            catch (XmlException ex)
            {
                output.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// Reads an export whose names are all in lowercase, first with case and then without it.
        /// </summary>
        /// <param name="path">The path of the export, such as <c>artifacts/orders/purchase-order-legacy-export.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void NameMatching(string path, TextWriter output)
        {
            string xml = File.ReadAllText(path);

            var options = new XmlSerializerOptions { PropertyNameCaseInsensitive = true };
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(xml, options)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer} with {order.Lines.Count} lines");
        }

        #endregion

    }

}
