using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A base type that <see cref="XmlRootAttribute"/> names <c>rss</c> in the namespace <c>urn:p</c>, which it declares
    /// with the prefix <c>p</c>.
    /// </summary>
    [XmlRoot("rss", Namespace = "urn:p")]
    [XmlNamespaceDeclaration("p", "urn:p")]
    public class PrefixedRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
