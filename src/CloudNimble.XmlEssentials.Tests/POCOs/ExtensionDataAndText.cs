using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and the text of its element, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndText
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlExtensionDataAttribute"/> and
        /// <see cref="XmlTextAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and text: the binder refuses it, which is what is tested.
        [XmlExtensionData]
        [XmlText]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
