using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of <see cref="PrefixedRssBase"/>, <c>urn:p</c>, and the declaration of its prefix
    /// with it.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class PrefixedInheritingFeed : PrefixedRssBase
    {
    }

}
