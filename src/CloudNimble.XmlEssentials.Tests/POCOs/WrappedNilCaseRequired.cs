using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A wrapper that must be present and may be nil, which <see langword="required"/> alone says.
    /// </summary>
    public sealed class WrappedNilCaseRequired
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        [XmlArray]
        public required List<string>? Items { get; set; }

        #endregion

    }

}
