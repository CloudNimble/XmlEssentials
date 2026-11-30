using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A self-referential type whose nested node may be absent and is never nil.
    /// </summary>
    public sealed class NeverNilNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the nested node, an element that is left out when it is null.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public NeverNilNode? Child { get; set; }

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
