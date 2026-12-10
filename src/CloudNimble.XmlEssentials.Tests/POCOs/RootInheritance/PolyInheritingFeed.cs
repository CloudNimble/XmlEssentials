using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A derived type of <see cref="PolyNamespacedBase"/> that takes its namespace, <c>urn:poly</c>.
    /// </summary>
    [XmlRoot(InheritNamespace = true)]
    public sealed class PolyInheritingFeed : PolyNamespacedBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member the base type does not have.
        /// </summary>
        public string? Extra { get; set; }

        #endregion

    }

}
