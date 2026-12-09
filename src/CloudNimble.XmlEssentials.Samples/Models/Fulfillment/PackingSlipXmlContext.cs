using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Fulfillment
{

    /// <summary>
    /// A context that only writes packing slips, in the lowercase, hyphenated names the warehouse system reads.
    /// </summary>
    [XmlSourceGenerationOptions(
        GenerationMode = XmlSourceGenerationMode.Serialization,
        OmitXmlDeclaration = true,
        PropertyNamingPolicy = XmlKnownNamingPolicy.KebabCaseLower)]
    [XmlSerializable<PackingSlip>]
    public partial class PackingSlipXmlContext : XmlSerializerContext
    {
    }

}
