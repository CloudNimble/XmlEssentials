namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type with no <see cref="CloudNimble.Text.Xml.Serialization.XmlRootAttribute"/> of its own, derived from a
    /// closed generic type that has one.
    /// </summary>
    public sealed class Int32RssFeed : GenericRssBase<int>
    {
    }

}
