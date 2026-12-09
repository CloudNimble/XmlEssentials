using System.Buffers;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Orders;
using CloudNimble.XmlEssentials.Samples.Models.Telemetry;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 25: flushes a <see cref="Utf8XmlWriter"/> while a client waits for the bytes, writes the names it repeats
    /// from UTF-8 it encoded once, and reuses one writer for many small messages.
    /// </summary>
    public static class ManageWriterLifetime
    {

        #region Fields

        private static readonly XmlEncodedText AlarmName = XmlEncodedText.Encode("Alarm");

        private static readonly XmlEncodedText CelsiusName = XmlEncodedText.Encode("Celsius");

        private static readonly XmlEncodedText TimeName = XmlEncodedText.Encode("Time");

        #endregion

        #region Public Methods

        /// <summary>
        /// Streams the readings above 85 °C from a telemetry export to a response body, flushing each alarm so that the
        /// client sees it at once, and ends the document properly when the export breaks off.
        /// </summary>
        /// <param name="readingsPath">The path of a telemetry export, such as <c>artifacts/telemetry/boiler-readings.xml</c>.</param>
        /// <param name="body">The response body.</param>
        /// <returns>A task that completes when every alarm has been written.</returns>
        public static async Task Run(string readingsPath, Stream body)
        {
            await using FileStream readings = File.OpenRead(readingsPath);
            await using var writer = new Utf8XmlWriter(body, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("Alarms");
            try
            {
                await foreach (SensorReading? reading in XmlSerializer.DeserializeAsyncEnumerable<SensorReading>(readings))
                {
                    if (reading is null || reading.Celsius <= 85)
                    {
                        continue;
                    }

                    writer.WriteStartElement(AlarmName);
                    writer.WriteAttributeString("sensor", reading.Sensor);
                    writer.WriteElementString(TimeName, reading.Time);
                    writer.WriteElementNumber(CelsiusName, reading.Celsius);
                    writer.WriteEndElement();

                    await writer.FlushAsync();
                }
            }
            catch (XmlException ex)
            {
                // Finish the document the client already has, and tell it why there are no more alarms.
                writer.WriteElementString("Incomplete", ex.Message);
            }

            writer.WriteEndElement();
        }

        /// <summary>
        /// Turns each line of a purchase order into its own message for a warehouse queue, with one writer and one buffer
        /// for all of them.
        /// </summary>
        /// <param name="orderPath">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives the messages, standing in for the queue.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void WriteMessages(string orderPath, TextWriter output)
        {
            using FileStream file = File.OpenRead(orderPath);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                ?? throw new InvalidDataException("The file holds a nil order.");

            var buffer = new ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { OmitXmlDeclaration = true });

            foreach (OrderLine line in order.Lines)
            {
                writer.WriteStartElement("PickRequest");
                writer.WriteAttributeNumber("order", order.Id);
                writer.WriteAttributeString("sku", line.Sku);
                writer.WriteAttributeNumber("quantity", line.Quantity);
                writer.WriteEndElement();
                writer.Flush();

                output.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));

                buffer.ResetWrittenCount();
                writer.Reset();
            }
        }

        #endregion

    }

}
