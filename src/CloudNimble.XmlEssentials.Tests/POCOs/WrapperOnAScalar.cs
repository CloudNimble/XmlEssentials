using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member that is not a collection, marked with <see cref="XmlArrayAttribute"/>, which names the element of a
    /// collection only.
    /// </summary>
    public sealed class WrapperOnAScalar
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value that the attribute says nothing about, its <c>IsNullable</c> included.
        /// </summary>
#pragma warning disable XMLESS2201 // The attribute is passed over on a member that is not a collection, which is what is tested.
        [XmlArray("Ignored", IsNullable = false)]
        public string? Value { get; set; }
#pragma warning restore XMLESS2201

        #endregion

    }

}
