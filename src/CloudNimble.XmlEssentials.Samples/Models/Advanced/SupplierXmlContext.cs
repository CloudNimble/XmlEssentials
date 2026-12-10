using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Advanced
{

    /// <summary>
    /// A source-generated context for the invoices suppliers send. A converter in the options it is created from is applied
    /// to the members of the type.
    /// </summary>
    [XmlSerializable<Invoice>]
    public partial class SupplierXmlContext : XmlSerializerContext
    {
    }

}
