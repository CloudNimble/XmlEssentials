using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both text and a wrapped collection, which is illegal.
    /// </summary>
    public sealed class TextAndArray
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlTextAttribute"/> and
        /// <see cref="XmlArrayAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Text and a wrapper: the binder refuses it, which is what is tested.
        [XmlText]
        [XmlArray]
        public string? Body { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
