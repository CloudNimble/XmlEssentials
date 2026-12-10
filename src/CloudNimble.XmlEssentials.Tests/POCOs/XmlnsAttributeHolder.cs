using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member mapped to the attribute name <c>xmlns</c>, which is a default namespace declaration and not a value.
    /// </summary>
    public sealed class XmlnsAttributeHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value that would be written as the declaration.
        /// </summary>
        [XmlAttribute("xmlns")]
        public string? Namespace { get; set; }

        #endregion

    }

}
