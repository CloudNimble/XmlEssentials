using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both mixed content and an attribute, which is illegal.
    /// </summary>
    public sealed class MixedAndAttribute
    {

        #region Public Properties

        /// <summary>
        /// Gets the content, annotated with both <see cref="XmlMixedAttribute"/> and
        /// <see cref="XmlAttributeAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Mixed content and an attribute: the binder refuses it, which is what is tested.
        [XmlAttribute]
        [XmlMixed]
        public List<XmlMixedContentItem> Content { get; } = [];
#pragma warning restore XMLESS2003

        #endregion

    }

}
