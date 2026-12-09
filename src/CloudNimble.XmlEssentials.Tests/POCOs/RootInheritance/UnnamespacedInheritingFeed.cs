using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of <see cref="RssBase"/>, whose attribute names the element and no namespace, so
    /// that it is in the default namespace of the options.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class UnnamespacedInheritingFeed : RssBase
    {
    }

}
