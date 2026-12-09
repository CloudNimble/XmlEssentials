namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type with no <see cref="CloudNimble.Text.Xml.Serialization.XmlRootAttribute"/> of its own between a namespaced
    /// base type and a type that inherits the namespace of its base.
    /// </summary>
    public class PlainRssMiddle : NamespacedRssBase
    {
    }

}
