using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of a base type that takes it from its own base type: <c>urn:base</c>.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class InheritingRssLeaf : InheritingRssFeed
    {
    }

}
