using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and an element of a named type, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndTypedElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlExtensionDataAttribute"/> and
        /// <see cref="XmlElementAttribute{T}"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and an element: the binder refuses it, which is what is tested.
        [XmlExtensionData]
        [XmlElement<XmlExtensionData>("e")]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
