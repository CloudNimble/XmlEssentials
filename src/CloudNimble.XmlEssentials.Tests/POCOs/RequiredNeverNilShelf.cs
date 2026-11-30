using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Required members that are never nil: one that may hold a derived type, and a collection with no wrapper.
    /// </summary>
    public sealed class RequiredNeverNilShelf
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the product, which may be a <see cref="Book"/> or a <see cref="Dvd"/>.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public required Product Featured { get; set; }

        /// <summary>
        /// Gets or sets the tags, repeated elements with no wrapper.
        /// </summary>
        [XmlElement(IsNullable = false)]
        public required List<string> Tag { get; set; }

        #endregion

    }

}
