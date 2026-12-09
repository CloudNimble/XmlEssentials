using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both text and an element of a named type, which is illegal.
    /// </summary>
    public sealed class TextAndTypedElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlTextAttribute"/> and
        /// <see cref="XmlElementAttribute{T}"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Text and an element: the binder refuses it, which is what is tested.
        [XmlElement<string>]
        [XmlText]
        public string? Body { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
