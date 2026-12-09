using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type whose attribute sets <see cref="XmlRootAttribute.Namespace"/> to <see langword="null"/>, which specifies no
    /// namespace, and inherits the namespace of its base type.
    /// </summary>
    [XmlRoot(Namespace = null, InheritNamespace = true)]
    public sealed class NullNamespaceInheritingFeed : NamespacedRssBase
    {
    }

}
