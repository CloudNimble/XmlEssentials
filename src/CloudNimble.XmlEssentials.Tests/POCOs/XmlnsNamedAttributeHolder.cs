using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An attribute member named <c>Xmlns</c>, which a naming policy that lower-cases the first letter turns into
    /// <c>xmlns</c>.
    /// </summary>
    public sealed class XmlnsNamedAttributeHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlAttribute]
        public string? Xmlns { get; set; }

        #endregion

    }

}
