namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A derived type of <see cref="PolyRssBase"/> with no
    /// <see cref="CloudNimble.Text.Xml.Serialization.XmlRootAttribute"/> of its own.
    /// </summary>
    public sealed class PolyRssFeed : PolyRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member the base type does not have.
        /// </summary>
        public string? Extra { get; set; }

        #endregion

    }

}
