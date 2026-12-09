using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Fulfillment;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 34: an order endpoint that is safe in a trimmed or Native AOT application, because every serializer call
    /// passes generated type info.
    /// </summary>
    public static class NativeAot
    {

        #region Public Methods

        /// <summary>
        /// Reads a purchase order from a request body and writes an acknowledgement to the response body.
        /// </summary>
        /// <param name="request">The body of the request, which holds a purchase order.</param>
        /// <param name="response">The body of the response.</param>
        /// <returns>A task that completes when the response is written.</returns>
        /// <exception cref="InvalidDataException">The request holds a nil order.</exception>
        public static async Task Run(Stream request, Stream response)
        {
            PurchaseOrder order = await XmlSerializer.DeserializeAsync(request, OrdersXmlContext.Default.PurchaseOrder)
                ?? throw new InvalidDataException("The request holds a nil order.");

            var acknowledgement = new OrderAcknowledgement
            {
                OrderId = order.Id,
                Lines = order.Lines.Count,
                Total = order.Lines.Sum(line => line.Quantity * line.UnitPrice),
            };

            await XmlSerializer.SerializeAsync(response, acknowledgement, OrdersXmlContext.Default.OrderAcknowledgement);
        }

        #endregion

    }

}
