using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A polymorphic shape whose discriminator attribute is named <c>xmlns</c>, which is a default namespace
    /// declaration and not a value.
    /// </summary>
    [XmlPolymorphic(TypeDiscriminatorPropertyName = "xmlns", DiscriminatorPlacement = XmlDiscriminatorPlacement.Attribute)]
    [XmlDerivedType<XmlnsDiscriminatedCircle>("circle")]
    public abstract class XmlnsDiscriminatedShape
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Label { get; set; }

        #endregion

    }

}
