using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type whose attribute names a namespace and inherits one, which the serializer refuses.
    /// </summary>
#pragma warning disable XMLESS3100 // Namespace with InheritNamespace: the serializer refuses it, which is what is tested.
    [XmlRoot(Namespace = "urn:own", InheritNamespace = true)]
    public sealed class NamespaceAndInheritingFeed : NamespacedRssBase
#pragma warning restore XMLESS3100
    {
    }

}
