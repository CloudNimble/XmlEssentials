using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Orders;
using CloudNimble.XmlEssentials.Samples.Models.Reference;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 39: accepts uploads from a source the application doesn't trust, and reads orders on several threads with one
    /// shared options instance.
    /// </summary>
    public static class SecurityAndThreadSafety
    {

        #region Fields

        /// <summary>
        /// The options every order is read with, on any thread. They are created once and become read-only on first use.
        /// </summary>
        private static readonly XmlSerializerOptions s_orders = new();

        #endregion

        #region Public Methods

        /// <summary>
        /// Accepts an uploaded purchase order with limits that fit the format: a size, a depth, and a length for names and values.
        /// </summary>
        /// <param name="path">The path of the uploaded file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The upload holds a nil order.</exception>
        public static void Run(string path, TextWriter output)
        {
            var limits = new XmlSerializerOptions
            {
                MaxDocumentByteCount = 16 * 1024,
                MaxDepth = 8,
                MaxNameByteCount = 64,
                MaxTextByteCount = 1024,
            };

            try
            {
                using FileStream upload = File.OpenRead(path);
                PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(upload, limits)
                    ?? throw new InvalidDataException("The upload holds a nil order.");

                output.WriteLine($"Accepted order {order.Id} from {order.Customer}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads a delivery whose carrier is named with <c>xsi:type</c>, which creates only a type the code declared.
        /// </summary>
        /// <param name="path">The path of the delivery, such as <c>artifacts/shipping/delivery-courier.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil delivery.</exception>
        public static void ReadDelivery(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                Delivery delivery = XmlSerializer.Deserialize<Delivery>(file)
                    ?? throw new InvalidDataException("The file holds a nil delivery.");

                output.WriteLine($"Order {delivery.OrderId} goes with {delivery.Carrier.Name}, a {delivery.Carrier.GetType().Name}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Totals several purchase orders at once, each on its own thread, with one shared options instance.
        /// </summary>
        /// <param name="paths">The paths of the purchase order files.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="System.AggregateException">A file holds a nil order, or isn't a purchase order.</exception>
        public static void TotalInParallel(string[] paths, TextWriter output)
        {
            var totals = new decimal[paths.Length];

            Parallel.For(0, paths.Length, i =>
            {
                using FileStream file = File.OpenRead(paths[i]);
                PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file, s_orders)
                    ?? throw new InvalidDataException($"{Path.GetFileName(paths[i])} holds a nil order.");

                totals[i] = order.Lines.Sum(line => line.Quantity * line.UnitPrice);
            });

            for (int i = 0; i < paths.Length; i++)
            {
                output.WriteLine($"{Path.GetFileName(paths[i])}: {totals[i]}");
            }

            output.WriteLine($"All orders: {totals.Sum()}");
        }

        #endregion

    }

}
