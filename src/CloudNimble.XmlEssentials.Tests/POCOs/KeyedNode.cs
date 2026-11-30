using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.Converters;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A self-referential type whose back-reference is written by a converter of its own, as the parent's name.
    /// </summary>
    public sealed class KeyedNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the parent, written as its name.
        /// </summary>
        [XmlConverter<KeyedNodeNameConverter>]
        public KeyedNode? Parent { get; set; }

        #endregion

    }

}
