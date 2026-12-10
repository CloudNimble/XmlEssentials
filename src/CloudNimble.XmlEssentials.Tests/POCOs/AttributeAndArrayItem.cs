using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both an attribute and the items of a collection, which is illegal.
    /// </summary>
    public sealed class AttributeAndArrayItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlAttributeAttribute"/> and
        /// <see cref="XmlArrayItemAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // An attribute and items: the binder refuses it, which is what is tested.
        [XmlAttribute]
        [XmlArrayItem("i")]
        public string? Code { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
