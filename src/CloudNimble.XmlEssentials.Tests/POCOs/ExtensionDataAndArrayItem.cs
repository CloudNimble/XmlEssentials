using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both extension data and the items of a collection, which is illegal.
    /// </summary>
    public sealed class ExtensionDataAndArrayItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the unmapped members, annotated with both <see cref="XmlExtensionDataAttribute"/> and
        /// <see cref="XmlArrayItemAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Extension data and items: the binder refuses it, which is what is tested.
        [XmlExtensionData]
        [XmlArrayItem("i")]
        public XmlExtensionData? Extra { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
