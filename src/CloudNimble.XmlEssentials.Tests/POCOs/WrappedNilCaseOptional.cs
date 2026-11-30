using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A wrapper that may be absent and may be nil, the default for a wrapped collection.
    /// </summary>
    public sealed class WrappedNilCaseOptional
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        [XmlArray]
        public List<string>? Items { get; set; }

        #endregion

    }

}
