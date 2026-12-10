using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Feeds
{

    /// <summary>
    /// The <c>channel</c> element of an <see cref="RssFeed"/>.
    /// </summary>
    public sealed class RssChannel
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the name of the channel.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the URL of the website the channel belongs to.
        /// </summary>
        public string? Link { get; set; }

        /// <summary>
        /// Gets or sets what the channel is about.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the entries, written as repeated <c>item</c> elements.
        /// </summary>
        [XmlElement("item")]
        public List<RssItem> Items { get; set; } = [];

        #endregion

    }

}
