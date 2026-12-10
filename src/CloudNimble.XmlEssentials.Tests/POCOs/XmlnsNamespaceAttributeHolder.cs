using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member mapped to an attribute in the <c>xmlns</c> namespace, which is a prefix declaration and not a value.
    /// </summary>
    public sealed class XmlnsNamespaceAttributeHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value that would be written as the declaration.
        /// </summary>
        [XmlAttribute("a", Namespace = "http://www.w3.org/2000/xmlns/")]
        public string? Namespace { get; set; }

        #endregion

    }

}
