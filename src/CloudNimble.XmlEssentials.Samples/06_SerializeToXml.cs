using System;
using System.Buffers;
using System.IO;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Orders;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 6: writes objects as XML with <see cref="XmlSerializer"/>, to each kind of destination.
    /// </summary>
    public static class SerializeToXml
    {

        #region Public Methods

        /// <summary>
        /// Writes a <see cref="PurchaseOrder"/>, with its address and lines, to an indented file.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void Run(string path)
        {
            var order = new PurchaseOrder
            {
                Id = 1047,
                Customer = "Fabrikam Outfitters",
                Placed = new DateOnly(2026, 3, 18),
                ShipTo = new Address { Street = "77 Alder Street", City = "Portland", Region = "OR", PostalCode = "97205" },
                Lines =
                [
                    new OrderLine { Sku = "DK-310", Description = "USB-C dock & charger", Quantity = 5, UnitPrice = 129.99m },
                    new OrderLine { Sku = "CB-005", Description = "HDMI cable, 2 m", Quantity = 10, UnitPrice = 8.75m },
                ],
            };

            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, order, options);
        }

        /// <summary>
        /// Serializes an object to a string, without the XML declaration, and with an XML 1.1 declaration.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Declaration(TextWriter output)
        {
            var shipTo = new Address { Street = "77 Alder Street", City = "Portland", Region = "OR", PostalCode = "97205" };

            output.WriteLine(XmlSerializer.Serialize(shipTo));

            var noDeclaration = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(shipTo, noDeclaration));

            var version11 = new XmlSerializerOptions { XmlVersion = XmlVersion.Version11 };
            output.WriteLine(XmlSerializer.Serialize(shipTo, version11));
        }

        /// <summary>
        /// Serializes a status update to a UTF-8 byte array, such as the body of a queue message.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ToUtf8Bytes(TextWriter output)
        {
            var status = new OrderStatus { OrderId = 1042, State = "Shipped", Carrier = "Contoso Freight", TrackingNumber = "CF-88412-7Q", Shipped = new DateTimeOffset(2026, 3, 16, 9, 42, 0, TimeSpan.Zero) };

            byte[] body = XmlSerializer.SerializeToUtf8Bytes(status);

            output.WriteLine($"{body.Length} bytes");
            output.WriteLine(Encoding.UTF8.GetString(body));
        }

        /// <summary>
        /// Serializes to an <see cref="IBufferWriter{T}"/> of bytes, such as a <c>PipeWriter</c>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ToBufferWriter(TextWriter output)
        {
            var status = new OrderStatus { OrderId = 1042, State = "Shipped", Carrier = "Contoso Freight", TrackingNumber = "CF-88412-7Q", Shipped = new DateTimeOffset(2026, 3, 16, 9, 42, 0, TimeSpan.Zero) };
            var buffer = new ArrayBufferWriter<byte>();

            XmlSerializer.Serialize(buffer, status);

            output.WriteLine($"{buffer.WrittenCount} bytes");
        }

        /// <summary>
        /// Writes a SOAP envelope with a <see cref="Utf8XmlWriter"/> and serializes the result object into its body.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void ToWriter(string path)
        {
            string soap = KnownNamespaces.Soap11["soap"];
            var status = new OrderStatus { OrderId = 1042, State = "Shipped", Carrier = "Contoso Freight", TrackingNumber = "CF-88412-7Q", Shipped = new DateTimeOffset(2026, 3, 16, 9, 42, 0, TimeSpan.Zero) };

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("soap", "Envelope", soap);
            writer.WriteStartElement("soap", "Body", soap);
            XmlSerializer.Serialize(writer, status);
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        /// <summary>
        /// Serializes a value whose type is known only at run time.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void RuntimeType(TextWriter output)
        {
            object value = new OrderLine { Sku = "CB-005", Description = "HDMI cable, 2 m", Quantity = 12, UnitPrice = 8.75m };
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            string xml = XmlSerializer.Serialize(value, value.GetType(), options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes to an <see cref="XmlDocument"/> and reads values from it.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ToDocument(TextWriter output)
        {
            var shipTo = new Address { Street = "77 Alder Street", City = "Portland", Region = "OR", PostalCode = "97205" };

            using XmlDocument document = XmlSerializer.SerializeToDocument(shipTo);

            XmlElement root = document.RootElement;
            output.WriteLine($"{root.LocalName}: {root.GetChild("City").GetString()}, {root.GetChild("Region").GetString()}");
        }

        #endregion

    }

}
