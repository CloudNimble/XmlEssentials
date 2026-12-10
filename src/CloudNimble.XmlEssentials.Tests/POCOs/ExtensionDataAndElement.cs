using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and an element, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlElementAttribute"/> and
        /// <see cref="XmlExtensionDataAttribute"/>, in that order.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and an element: the binder refuses it, which is what is tested.
        [XmlElement("e")]
        [XmlExtensionData]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
