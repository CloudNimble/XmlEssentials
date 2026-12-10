using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that <see cref="XmlRootAttribute"/> names <c>feed</c>, in the namespace of its base type.
    /// </summary>
    [XmlRoot("feed", InheritNamespace = true)]
    public sealed class NamedInheritingRssFeed : NamespacedRssBase
    {
    }

}
