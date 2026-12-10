using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member mapped to an attribute with the local name <c>xmlns</c> in a namespace of its own, which is an
    /// ordinary attribute.
    /// </summary>
    public sealed class ForeignXmlnsAttributeHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlAttribute("xmlns", Namespace = "urn:x")]
        public string? Value { get; set; }

        #endregion

    }

}
