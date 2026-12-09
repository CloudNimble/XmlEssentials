using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both text written as CDATA and the items of a collection, which is illegal.
    /// </summary>
    public sealed class CDataAndArrayItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value annotated with both <see cref="XmlCDataAttribute"/> and
        /// <see cref="XmlArrayItemAttribute{T}"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Text and items: the binder refuses it, which is what is tested.
        [XmlCData]
        [XmlArrayItem<string>("i")]
        public string? Body { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
