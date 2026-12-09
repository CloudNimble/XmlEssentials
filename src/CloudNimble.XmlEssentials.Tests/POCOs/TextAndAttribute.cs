using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member mapped as both text and an attribute, which is illegal.
    /// </summary>
    public sealed class TextAndAttribute
    {

        #region Public Properties

        /// <summary>
        /// Gets the value.
        /// </summary>
#pragma warning disable XMLESS2003 // Text and an attribute: the binder refuses it, which is what is tested.
        [XmlText]
        [XmlAttribute]
        public string? Value { get; set; }
#pragma warning restore XMLESS2003

        #endregion

    }

}
