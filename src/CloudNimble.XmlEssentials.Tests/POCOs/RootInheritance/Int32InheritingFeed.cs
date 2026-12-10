using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of a closed generic base type, <c>urn:gen</c>.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class Int32InheritingFeed : GenericNamespacedRssBase<int>
    {
    }

}
