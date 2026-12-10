using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A base type that <see cref="XmlRootAttribute"/> names <c>shape</c> in the namespace <c>urn:shape</c>, whose derived
    /// type, which inherits that namespace, is told apart by the name of its element.
    /// </summary>
    [XmlRoot("shape", Namespace = "urn:shape")]
    [XmlDerivedType<ElementNamedInheritingFeed>("feed")]
    public class ElementNamedRssBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
