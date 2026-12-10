using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both an attribute and a wrapped collection, which is illegal.
    /// </summary>
    public sealed class AttributeAndArray
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlAttributeAttribute"/> and
        /// <see cref="XmlArrayAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // An attribute and a wrapper: the binder refuses it, which is what is tested.
        [XmlArray]
        [XmlAttribute]
        public string? Code { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
