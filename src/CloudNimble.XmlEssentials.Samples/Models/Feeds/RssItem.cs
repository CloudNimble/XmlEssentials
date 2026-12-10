namespace CloudNimble.XmlEssentials.Samples.Models.Feeds
{

    /// <summary>
    /// One <c>item</c> of an <see cref="RssChannel"/>.
    /// </summary>
    public sealed class RssItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the headline.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the URL of the full entry.
        /// </summary>
        public string? Link { get; set; }

        /// <summary>
        /// Gets or sets the date the entry was published, in the RFC 822 form RSS uses.
        /// </summary>
        public string? PubDate { get; set; }

        /// <summary>
        /// Gets or sets the category of the entry.
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// Gets or sets the summary of the entry.
        /// </summary>
        public string? Description { get; set; }

        #endregion

    }

}
