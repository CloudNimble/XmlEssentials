using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A self-referential type whose nested node is not written when it is null.
    /// </summary>
    public sealed class NullSkippingNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the nested node, left out when it is null.
        /// </summary>
        [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull)]
        public NullSkippingNode? Child { get; set; }

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
