using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A self-referential type whose nested node must be present and is never nil.
    /// </summary>
    public sealed class RequiredNeverNilNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the nested node.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public required RequiredNeverNilNode Child { get; set; }

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
