using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// Holds types derived from ones that <see cref="XmlRootAttribute"/> names: as a member, as the items of a
    /// wrapped collection, as an element chosen by its type, and as a derived type written as <c>xsi:type</c>.
    /// </summary>
    public sealed class RssFeedHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets an element written under the element of its type: <c>rss</c> or <c>RssFeed</c>.
        /// </summary>
        [XmlElement<RssBase>]
        [XmlElement<RssFeed>]
        public RssBase? Chosen { get; set; }

        /// <summary>
        /// Gets or sets a member of the derived type.
        /// </summary>
        public RssFeed? Feed { get; set; }

        /// <summary>
        /// Gets or sets a wrapped collection of the derived type.
        /// </summary>
        [XmlArray]
        public List<RssFeed> Feeds { get; set; } = [];

        /// <summary>
        /// Gets or sets a member of the base type that may hold the derived type.
        /// </summary>
        public PolyRssBase? Poly { get; set; }

        #endregion

    }

}
