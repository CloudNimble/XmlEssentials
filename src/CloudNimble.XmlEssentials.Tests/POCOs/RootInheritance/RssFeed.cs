namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A type with no <see cref="CloudNimble.Text.Xml.Serialization.XmlRootAttribute"/> of its own, derived from one
    /// that has one.
    /// </summary>
    public class RssFeed : RssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member the base type does not have.
        /// </summary>
        public string? Extra { get; set; }

        #endregion

    }

}
