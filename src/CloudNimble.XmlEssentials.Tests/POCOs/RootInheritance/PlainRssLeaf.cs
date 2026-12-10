using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type that takes the namespace of <see cref="PlainRssMiddle"/>, which has no attribute and so is in the default
    /// namespace of the options.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class PlainRssLeaf : PlainRssMiddle
    {
    }

}
