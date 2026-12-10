using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type with a required field that is always ignored, which is bound only when the options include fields.
    /// </summary>
    public sealed class IgnoredRequiredField
    {

        #region Fields

        /// <summary>
        /// A value that is required by the C# modifier and never read or written.
        /// </summary>
        [XmlIgnore]
        public required string Name;

        #endregion

    }

}
