using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Fields that <see cref="XmlRequiredAttribute"/> makes required: one that may be nil and one that is never nil.
    /// </summary>
    public sealed class NilCaseField
    {

        #region Fields

        /// <summary>
        /// The code, which a document must give and never as nil.
        /// </summary>
        [XmlRequired]
        [XmlElement(IsNullable = false)]
        public string Code = "";

        /// <summary>
        /// The note, which a document must give and may give as nil.
        /// </summary>
        [XmlRequired]
        public string? Note;

        #endregion

    }

}
