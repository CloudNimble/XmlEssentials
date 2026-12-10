using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Migration;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 40: reads and writes the documents that <c>System.Xml.Serialization.XmlSerializer</c> wrote, with classes moved
    /// to <see cref="XmlSerializer"/>.
    /// </summary>
    public static class MigrateFromXmlSerializer
    {

        #region Public Methods

        /// <summary>
        /// Reads a purchase order that the old serializer wrote, into a class whose mapping attributes carried over unchanged.
        /// </summary>
        /// <param name="path">The path of the order, such as <c>artifacts/archive/purchase-order-2019.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}");
            foreach (OrderLine line in order.Lines)
            {
                output.WriteLine($"  {line.Sku}: {line.Description}");
            }
        }

        /// <summary>
        /// Reads a payment that the old serializer wrote with an <c>xsi:type</c> attribute, as the derived type it names.
        /// </summary>
        /// <param name="path">The path of the payment, such as <c>artifacts/archive/payment-card.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil payment.</exception>
        public static void ReadPayment(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Payment payment = XmlSerializer.Deserialize<Payment>(file)
                ?? throw new InvalidDataException("The file holds a nil payment.");

            output.WriteLine($"{payment.GetType().Name}: {payment.Amount}");
        }

        /// <summary>
        /// Reads a booking into an internal record with a constructor, a <see langword="required"/> member, and a dictionary,
        /// none of which the old serializer can map.
        /// </summary>
        /// <param name="path">The path of the booking, such as <c>artifacts/bookings/reservation-204.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil booking.</exception>
        public static void ReadReservation(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Reservation reservation = XmlSerializer.Deserialize<Reservation>(file)
                ?? throw new InvalidDataException("The file holds a nil booking.");

            output.WriteLine($"{reservation.Guest}, room {reservation.Room}, {reservation.Nights} nights");
            foreach ((string item, decimal amount) in reservation.Charges)
            {
                output.WriteLine($"  {item}: {amount}");
            }

            output.WriteLine($"  Total: {reservation.Charges.Values.Sum()}");
        }

        /// <summary>
        /// Reads a shipment that the old serializer wrote to a <see cref="StringWriter"/> and that was stored as text, so its
        /// declaration says <c>utf-16</c>.
        /// </summary>
        /// <param name="path">The path of the stored text, such as <c>artifacts/archive/shipment-from-database.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The text holds a nil shipment.</exception>
        public static void ReadStoredText(string path, TextWriter output)
        {
            string xml = File.ReadAllText(path);
            ArchivedShipment shipment = XmlSerializer.Deserialize<ArchivedShipment>(xml)
                ?? throw new InvalidDataException("The text holds a nil shipment.");

            output.WriteLine($"{shipment.Carrier}: {string.Join(", ", shipment.Packages)}");
            output.WriteLine($"Shipped {shipment.ShippedOn:u} ({shipment.ShippedOn.Kind}), {shipment.Status}");
            output.WriteLine($"No tracking number: {shipment.TrackingNumber is null}");
        }

        /// <summary>
        /// Reads an order that the old serializer wrote and writes it again, asynchronously, as the serializer writes it today.
        /// </summary>
        /// <param name="sourcePath">The path of the order, such as <c>artifacts/archive/purchase-order-2019.xml</c>.</param>
        /// <param name="destination">The stream that receives the order.</param>
        /// <returns>A task that completes when the order is written.</returns>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static async Task ResaveAsync(string sourcePath, Stream destination)
        {
            await using FileStream source = File.OpenRead(sourcePath);
            PurchaseOrder order = await XmlSerializer.DeserializeAsync<PurchaseOrder>(source)
                ?? throw new InvalidDataException("The file holds a nil order.");

            await XmlSerializer.SerializeAsync(destination, order);
        }

        /// <summary>
        /// Writes a shipment whose class has no mapping attributes, with the options the caller chooses.
        /// </summary>
        /// <param name="path">The path of the shipment file to write.</param>
        /// <param name="options">The options to write with, such as options created from <see cref="XmlSerializerDefaults.Bcl"/>.</param>
        public static void WriteShipment(string path, XmlSerializerOptions options)
        {
            var shipment = new Shipment
            {
                Carrier = "Contoso Freight",
                Insured = true,
                Packages = ["PKG-1", "PKG-2"],
                ShippedOn = new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc),
                Status = ShipmentStatus.InTransit,
                TrackingNumber = null,
                Weight = 12.50m,
            };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, shipment, options);
        }

        #endregion

    }

}
