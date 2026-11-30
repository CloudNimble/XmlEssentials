using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type whose member marked as both extension data and an attribute is always ignored, so it is never mapped.
    /// </summary>
    public sealed class IgnoredExtensionDataAndAttribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value that is mapped.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets a value annotated with <see cref="XmlExtensionDataAttribute"/> and
        /// <see cref="XmlAttributeAttribute"/>, and always ignored.
        /// </summary>
        [XmlExtensionData]
        [XmlAttribute]
        [XmlIgnore]
        public XmlExtensionData? Extra { get; set; }

        #endregion

    }

}
