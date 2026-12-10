using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type whose attribute puts it in no namespace and inherits a namespace, which the serializer refuses: an empty
    /// namespace is a namespace that is specified.
    /// </summary>
#pragma warning disable XMLESS3100 // Namespace with InheritNamespace: the serializer refuses it, which is what is tested.
    [XmlRoot(Namespace = "", InheritNamespace = true)]
    public sealed class EmptyNamespaceAndInheritingFeed : NamespacedRssBase
#pragma warning restore XMLESS3100
    {
    }

}
