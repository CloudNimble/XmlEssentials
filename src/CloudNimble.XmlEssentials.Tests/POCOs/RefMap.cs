using System.Collections.Generic;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that holds instances of itself as the values of a dictionary.
    /// </summary>
    public sealed class RefMap
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the entries.
        /// </summary>
        public Dictionary<string, RefMap?> Map { get; set; } = [];

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
