using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// A source-generated context for the documents an order service reads and replies with. The generator adds the
    /// other half of this class.
    /// </summary>
    [XmlSerializable<PurchaseOrder>]
    [XmlSerializable<OrderAcknowledgement>]
    public partial class OrdersXmlContext : XmlSerializerContext
    {
    }

}
