using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// A source-generated context for invoices, kept apart from <see cref="OrdersXmlContext"/> as the billing code is.
    /// </summary>
    [XmlSerializable<Invoice>]
    public partial class BillingXmlContext : XmlSerializerContext
    {
    }

}
