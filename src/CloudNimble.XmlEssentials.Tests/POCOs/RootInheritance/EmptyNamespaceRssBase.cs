using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A base type that <see cref="XmlRootAttribute"/> names <c>rss</c> and puts in no namespace, whatever the options say.
    /// </summary>
    [XmlRoot("rss", Namespace = "")]
    public class EmptyNamespaceRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
