using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that inherits the namespace of <see cref="BaselessInheritingFeed"/>, whose own attribute the serializer
    /// refuses, so that it is refused for its base type.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class BaselessInheritingLeaf : BaselessInheritingFeed
    {
    }

}
