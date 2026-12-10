using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type that maps one collection as both a wrapped collection and its own elements, which is illegal.
    /// </summary>
    public sealed class ArrayAndElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the items, annotated with both <see cref="XmlArrayAttribute"/> and <see cref="XmlElementAttribute"/>.
        /// </summary>
#pragma warning disable XMLESS2003 // A wrapper and an element: the binder refuses it, which is what is tested.
        [XmlArray("w")]
        [XmlElement("e")]
        public List<string> Tags { get; set; } = [];
#pragma warning restore XMLESS2003

        #endregion

    }

}
