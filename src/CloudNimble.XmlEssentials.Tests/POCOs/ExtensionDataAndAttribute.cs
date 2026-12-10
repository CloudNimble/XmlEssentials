using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and an attribute, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndAttribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlExtensionDataAttribute"/> and
        /// <see cref="XmlAttributeAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and an attribute: the binder refuses it, which is what is tested.
        [XmlExtensionData]
        [XmlAttribute]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
