using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Feeds
{

    /// <summary>
    /// An RSS 2.0 feed, in the shape of <c>artifacts/feeds/release-notes.rss</c>.
    /// </summary>
    /// <remarks>
    /// RSS names are camelCase. The samples read the feed with <c>XmlNamingPolicy.CamelCase</c>, so only the names that
    /// don't follow from a property name are given here.
    /// </remarks>
    [XmlRoot("rss")]
    public sealed class RssFeed
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the RSS version, from the <c>version</c> attribute.
        /// </summary>
        [XmlAttribute]
        public string? Version { get; set; }

        /// <summary>
        /// Gets or sets the channel the feed describes.
        /// </summary>
        public RssChannel Channel { get; set; } = new();

        #endregion

    }

}
