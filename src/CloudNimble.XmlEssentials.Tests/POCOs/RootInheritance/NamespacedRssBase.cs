using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A base type that <see cref="XmlRootAttribute"/> names <c>rss</c> in the namespace <c>urn:base</c>.
    /// </summary>
    [XmlRoot("rss", Namespace = "urn:base")]
    public class NamespacedRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
