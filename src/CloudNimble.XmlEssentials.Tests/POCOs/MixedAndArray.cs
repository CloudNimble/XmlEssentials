using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one member as both mixed content and a wrapped collection, which is illegal.
    /// </summary>
    public sealed class MixedAndArray
    {

        #region Public Properties

        /// <summary>
        /// Gets the content, annotated with both <see cref="XmlMixedAttribute"/> and <see cref="XmlArrayAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // Mixed content and a wrapper: the binder refuses it, which is what is tested.
        [XmlArray("w")]
        [XmlMixed]
        public List<XmlMixedContentItem> Content { get; } = [];
#pragma warning restore XMLESS2003

        #endregion

    }

}
