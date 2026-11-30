using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.Converters;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A link that a converter of its own writes, by handing its target to the built-in object converter.
    /// </summary>
    [XmlConverter<NodeLinkConverter>]
    public sealed class NodeLink
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the node the link points to.
        /// </summary>
        public LinkedNode? Target { get; set; }

        #endregion

    }

}
