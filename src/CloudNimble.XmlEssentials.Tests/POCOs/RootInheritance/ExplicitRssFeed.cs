using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type whose attribute names the namespace of its base type, <c>urn:base</c>, itself: what
    /// <see cref="InheritingRssFeed"/> is compared with.
    /// </summary>
    [XmlRoot(Namespace = "urn:base")]
    public sealed class ExplicitRssFeed : NamespacedRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member the base type does not have.
        /// </summary>
        public string? Extra { get; set; }

        #endregion

    }

}
