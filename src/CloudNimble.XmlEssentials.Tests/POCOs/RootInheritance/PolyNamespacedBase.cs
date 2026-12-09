using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A base type that <see cref="XmlRootAttribute"/> names <c>poly</c> in the namespace <c>urn:poly</c>, whose derived
    /// type, which inherits that namespace, is written as <c>xsi:type</c>.
    /// </summary>
    [XmlRoot("poly", Namespace = "urn:poly")]
    [XmlPolymorphic(DiscriminatorPlacement = XmlDiscriminatorPlacement.XsiType)]
    [XmlDerivedType<PolyInheritingFeed>("PolyInheritingFeed")]
    public class PolyNamespacedBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
