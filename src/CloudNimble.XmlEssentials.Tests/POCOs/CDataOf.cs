using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element whose content is a value of <typeparamref name="T"/>, written as CDATA.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    [XmlRoot("v")]
    public sealed class CDataOf<T>
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        [XmlCData]
        public T? Value { get; set; }

        #endregion

    }

}
