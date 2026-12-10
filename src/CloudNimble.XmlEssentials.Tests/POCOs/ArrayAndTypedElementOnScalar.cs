using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member that is not a collection as both a wrapped collection and an element of a named
    /// type, which is illegal.
    /// </summary>
    public sealed class ArrayAndTypedElementOnScalar
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlArrayAttribute"/> and
        /// <see cref="XmlElementAttribute{T}"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // A wrapper and an element: the binder refuses it, which is what is tested.
        [XmlArray("w")]
        [XmlElement<string>]
        public string? Name { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
