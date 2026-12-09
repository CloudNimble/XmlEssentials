using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Advanced;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 35: reads partners' documents whose values have formats of their own, with converters registered through
    /// options, through an attribute, through a factory, and with a source-generated context, and writes documents back
    /// in those formats with the same converters.
    /// </summary>
    public static class CustomConverters
    {

        #region Fields

        /// <summary>
        /// The supplier context, created once from options that hold the converters for the supplier's formats.
        /// </summary>
        private static readonly SupplierXmlContext s_supplier = new(new XmlSerializerOptions
        {
            Converters = { new MoneyConverter(), new CompactDateConverter() },
        });

        #endregion

        #region Public Methods

        /// <summary>
        /// Reads a supplier's invoice, whose dates are written as <c>yyyyMMdd</c> and whose total carries its currency, with two
        /// converters in <see cref="XmlSerializerOptions.Converters"/>.
        /// </summary>
        /// <param name="path">The path of the invoice file, such as <c>artifacts/billing/supplier-invoice.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil invoice.</exception>
        public static void Run(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { Converters = { new MoneyConverter(), new CompactDateConverter() } };

            using FileStream file = File.OpenRead(path);
            Invoice invoice = XmlSerializer.Deserialize<Invoice>(file, options)
                ?? throw new InvalidDataException("The file holds a nil invoice.");

            output.WriteLine($"{invoice.Number} from {invoice.Supplier}: {invoice.Total.Amount} {invoice.Total.Currency}, due {invoice.Due:yyyy-MM-dd}");
        }

        /// <summary>
        /// Reads a list of warehouses whose positions <see cref="GeoPointConverter"/> reads, because <see cref="GeoPoint"/>
        /// names it with <c>[XmlConverter]</c>.
        /// </summary>
        /// <param name="path">The path of the warehouse list, such as <c>artifacts/shipping/warehouses.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil list.</exception>
        public static void RegisterOnType(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            WarehouseDirectory directory = XmlSerializer.Deserialize<WarehouseDirectory>(file)
                ?? throw new InvalidDataException("The file holds a nil warehouse list.");

            foreach (Warehouse warehouse in directory.Warehouses)
            {
                output.WriteLine($"{warehouse.Name}: {warehouse.Location.Latitude}, {warehouse.Location.Longitude}");
            }
        }

        /// <summary>
        /// Reads a carrier's status update, whose values are lowercase words joined by hyphens, with a factory that makes a
        /// converter for each enumeration.
        /// </summary>
        /// <param name="path">The path of the status update, such as <c>artifacts/shipping/tracking-1042.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil update.</exception>
        public static void UseFactory(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { Converters = { new KebabCaseEnumConverterFactory() } };

            using FileStream file = File.OpenRead(path);
            OrderTracking tracking = XmlSerializer.Deserialize<OrderTracking>(file, options)
                ?? throw new InvalidDataException("The file holds a nil status update.");

            output.WriteLine($"Order {tracking.OrderId}: {tracking.Status}, {tracking.Priority}");
        }

        /// <summary>
        /// Reads a supplier's invoice with a source-generated context created from options that hold the converters.
        /// </summary>
        /// <param name="path">The path of the invoice file, such as <c>artifacts/billing/supplier-invoice.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil invoice.</exception>
        public static void UseWithSourceGeneration(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Invoice invoice = XmlSerializer.Deserialize(file, s_supplier.Invoice)
                ?? throw new InvalidDataException("The file holds a nil invoice.");

            output.WriteLine($"{invoice.Number} from {invoice.Supplier}: {invoice.Total.Amount} {invoice.Total.Currency}, due {invoice.Due:yyyy-MM-dd}");
        }

        /// <summary>
        /// Returns a supplier's invoice with the total the supplier agreed to, in the supplier's own format, with the same
        /// converters that read it.
        /// </summary>
        /// <param name="path">The path of the invoice file, such as <c>artifacts/billing/supplier-invoice.xml</c>.</param>
        /// <param name="agreedAmount">The amount the supplier agreed to, in the invoice's currency.</param>
        /// <param name="correctedPath">The path of the corrected invoice to write.</param>
        /// <exception cref="InvalidDataException">The file holds a nil invoice.</exception>
        public static void CorrectInvoice(string path, decimal agreedAmount, string correctedPath)
        {
            var options = new XmlSerializerOptions
            {
                Converters = { new MoneyConverter(), new CompactDateConverter() },
                NewLine = "\n",
                WriteIndented = true,
            };

            Invoice invoice = XmlSerializer.Deserialize<Invoice>(File.ReadAllBytes(path), options)
                ?? throw new InvalidDataException("The file holds a nil invoice.");

            invoice.Total = new Money(agreedAmount, invoice.Total.Currency);

            using FileStream file = File.Create(correctedPath);
            XmlSerializer.Serialize(file, invoice, options);
        }

        /// <summary>
        /// Writes a new site in the logistics system's format, whose position <see cref="GeoPointConverter"/> writes.
        /// </summary>
        /// <param name="name">The name of the site, such as <c>LAX-1</c>.</param>
        /// <param name="location">The position of the site.</param>
        /// <param name="path">The path of the file to write.</param>
        public static void RegisterSite(string name, GeoPoint location, string path)
        {
            var options = new XmlSerializerOptions { NewLine = "\n", WriteIndented = true };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, new Warehouse { Name = name, Location = location }, options);
        }

        /// <summary>
        /// Writes a status update in the carrier's format, with the factory that reads the carrier's updates.
        /// </summary>
        /// <param name="orderId">The order the update is about.</param>
        /// <param name="status">The status of the order.</param>
        /// <param name="priority">The priority the carrier gives the order.</param>
        /// <param name="path">The path of the file to write.</param>
        public static void SendStatusUpdate(int orderId, OrderStatus status, Priority priority, string path)
        {
            var options = new XmlSerializerOptions
            {
                Converters = { new KebabCaseEnumConverterFactory() },
                NewLine = "\n",
                WriteIndented = true,
            };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, new OrderTracking { OrderId = orderId, Status = status, Priority = priority }, options);
        }

        #endregion

    }

}
