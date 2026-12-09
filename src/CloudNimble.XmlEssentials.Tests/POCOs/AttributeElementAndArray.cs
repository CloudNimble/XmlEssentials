using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as an attribute, an element and a wrapped collection, which is illegal.
    /// </summary>
    public sealed class AttributeElementAndArray
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with <see cref="XmlArrayAttribute"/>, <see cref="XmlElementAttribute"/> and
        /// <see cref="XmlAttributeAttribute"/>, in that order.
        /// </summary>
#pragma warning disable XMLESS2003 // Three placements: the binder refuses them, which is what is tested.
        [XmlArray]
        [XmlElement]
        [XmlAttribute]
        public string? Code { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
