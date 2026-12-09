using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of <see cref="EmptyNamespaceRssBase"/>: no namespace.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class EmptyNamespaceInheritingFeed : EmptyNamespaceRssBase
    {
    }

}
