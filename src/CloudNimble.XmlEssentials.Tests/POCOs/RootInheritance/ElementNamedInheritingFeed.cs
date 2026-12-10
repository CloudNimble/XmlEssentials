using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A derived type of <see cref="ElementNamedRssBase"/> that takes its namespace, <c>urn:shape</c>.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class ElementNamedInheritingFeed : ElementNamedRssBase
    {
    }

}
