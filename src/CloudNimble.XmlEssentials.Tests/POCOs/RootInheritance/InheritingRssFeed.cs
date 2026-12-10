using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type whose <see cref="XmlRootAttribute"/> takes the namespace of its base type, <c>urn:base</c>, and names
    /// nothing else.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public class InheritingRssFeed : NamespacedRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member the base type does not have.
        /// </summary>
        public string? Extra { get; set; }

        #endregion

    }

}
