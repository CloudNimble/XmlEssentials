namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type with no <see cref="CloudNimble.Text.Xml.Serialization.XmlRootAttribute"/> of its own, derived from one
    /// whose attribute sets a namespace.
    /// </summary>
    public sealed class NamespacedRssFeed : NamespacedRssBase
    {
    }

}
