using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and mixed content, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndMixed
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlMixedAttribute"/> and
        /// <see cref="XmlExtensionDataAttribute"/>, in that order.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and mixed content: the binder refuses it, which is what is tested.
        [XmlMixed]
        [XmlExtensionData]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
