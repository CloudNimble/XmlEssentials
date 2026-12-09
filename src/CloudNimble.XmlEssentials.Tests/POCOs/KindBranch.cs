using System.Collections.Generic;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A node that holds other nodes, by name.
    /// </summary>
    public sealed class KindBranch : KindNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the nodes below this one.
        /// </summary>
        public Dictionary<string, KindNode?> Parts { get; set; } = [];

        #endregion

    }

}
