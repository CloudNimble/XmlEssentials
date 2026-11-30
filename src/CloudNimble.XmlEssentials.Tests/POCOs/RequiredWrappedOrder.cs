using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Collections in wrappers that a document must have, one made required by C# and one by
    /// <see cref="XmlRequiredAttribute"/>.
    /// </summary>
    public sealed class RequiredWrappedOrder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the codes, which <see cref="XmlRequiredAttribute"/> makes required.
        /// </summary>
        [XmlRequired]
        [XmlArray("Codes")]
        [XmlArrayItem("Code")]
        public List<int>? Codes { get; set; }

        /// <summary>
        /// Gets or sets the lines, a <see langword="required"/> member.
        /// </summary>
        [XmlArray("Lines")]
        [XmlArrayItem("Line")]
        public required List<string> Lines { get; set; }

        #endregion

    }

}
