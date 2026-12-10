using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both an attribute and an element of a named type, which is illegal.
    /// </summary>
    public sealed class AttributeAndTypedElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlAttributeAttribute"/> and
        /// <see cref="XmlElementAttribute{T}"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // An attribute and an element: the binder refuses it, which is what is tested.
        [XmlAttribute]
        [XmlElement<string>("e")]
        public string? Code { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
