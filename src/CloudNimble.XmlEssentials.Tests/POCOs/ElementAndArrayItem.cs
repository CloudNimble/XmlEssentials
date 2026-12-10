using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type whose collection has no wrapper and names its items, which go together.
    /// </summary>
    public sealed class ElementAndArrayItem
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items, annotated with both <see cref="XmlElementAttribute"/> and
        /// <see cref="XmlArrayItemAttribute"/>.
        /// </summary>
        [XmlElement("e")]
        [XmlArrayItem("i")]
        public List<string> Tags { get; set; } = [];

        #endregion

    }

}
