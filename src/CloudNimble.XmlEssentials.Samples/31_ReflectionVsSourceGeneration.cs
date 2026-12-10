using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Fulfillment;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 31: reads the same purchase order with reflection, with a source-generated context, and through an
    /// interceptor.
    /// </summary>
    public static class ReflectionVsSourceGeneration
    {

        #region Public Methods

        /// <summary>
        /// Reads a purchase order with options and no context, so the serializer builds the contract with reflection.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void Run(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions();

            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file, options)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}: {order.Lines.Count} lines");
            output.WriteLine($"Read with reflection: {options.TypeInfoResolver is DefaultXmlTypeInfoResolver}");
        }

        /// <summary>
        /// Reads a purchase order with an interceptor: the call names only the type, and the generator redirects it to the
        /// context that lists the type.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void Interceptors(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize<PurchaseOrder>(file)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}: {order.Lines.Count} lines");
        }

        /// <summary>
        /// Reads a purchase order with the type info of a source-generated context, so no reflection runs.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil order.</exception>
        public static void SourceGeneration(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            PurchaseOrder order = XmlSerializer.Deserialize(file, OrdersXmlContext.Default.PurchaseOrder)
                ?? throw new InvalidDataException("The file holds a nil order.");

            output.WriteLine($"Order {order.Id} from {order.Customer}: {order.Lines.Count} lines");
        }

        #endregion

    }

}
