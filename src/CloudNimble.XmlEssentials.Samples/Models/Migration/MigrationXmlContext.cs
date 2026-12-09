using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Migration
{

    /// <summary>
    /// A source-generated context for the purchase order that the migration sample moved from
    /// <c>System.Xml.Serialization</c>, in place of an <c>sgen</c> serializer assembly.
    /// </summary>
    [XmlSerializable<PurchaseOrder>]
    internal sealed partial class MigrationXmlContext : XmlSerializerContext
    {
    }

}
