using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A wrapper that may be absent and is never nil.
    /// </summary>
    public sealed class WrappedNilCaseOptionalNeverNil
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        [XmlArray(IsNullable = false)]
        public List<string>? Items { get; set; }

        #endregion

    }

}
