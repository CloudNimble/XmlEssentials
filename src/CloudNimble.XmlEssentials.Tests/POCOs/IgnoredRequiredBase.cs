using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type with a required virtual member that is always ignored, which a derived type overrides.
    /// </summary>
    /// <remarks>
    /// XMLESS2100 reports the type when it is compiled. It is suppressed here so that the tests can show what the
    /// serializer does with it at run time.
    /// </remarks>
#pragma warning disable XMLESS2100 // The type is the subject of the test.
    public class IgnoredRequiredBase
#pragma warning restore XMLESS2100
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value that is required and never read or written.
        /// </summary>
        [XmlRequired]
        [XmlIgnore]
        public virtual string Name { get; set; } = "n";

        #endregion

    }

}
