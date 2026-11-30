using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.Converters;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// CDATA content whose member has a converter of its own.
    /// </summary>
    [XmlRoot("v")]
    public sealed class CDataHex
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value, written in hexadecimal.
        /// </summary>
        [XmlCData]
        [XmlConverter<HexInt32Converter>]
        public int Value { get; set; }

        #endregion

    }

}
