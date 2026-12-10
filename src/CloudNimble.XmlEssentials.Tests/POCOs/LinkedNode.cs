namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A node that reaches other nodes, itself among them, through a <see cref="NodeLink"/>.
    /// </summary>
    public sealed class LinkedNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the link.
        /// </summary>
        public NodeLink? Link { get; set; }

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
