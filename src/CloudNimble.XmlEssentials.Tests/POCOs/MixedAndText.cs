using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both mixed content and text, which is illegal.
    /// </summary>
    public sealed class MixedAndText
    {

        #region Public Properties

        /// <summary>
        /// Gets the content, annotated with both <see cref="XmlMixedAttribute"/> and <see cref="XmlTextAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Mixed content and text: the binder refuses it, which is what is tested.
        [XmlMixed]
        [XmlText]
        public List<XmlMixedContentItem> Content { get; } = [];
#pragma warning restore XMLESS2003

        #endregion

    }

}
