using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A wrapper that must be present and is never nil.
    /// </summary>
    public sealed class WrappedNilCaseRequiredNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        [XmlArray(IsNullable = false)]
        public required List<string> Items { get; set; }

        #endregion

    }

}
