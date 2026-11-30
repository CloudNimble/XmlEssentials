namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Where an attribute puts a property or field in the document. A member has one placement, except that the items
    /// of a collection are named beside its elements or its wrapper.
    /// </summary>
    /// <remarks>
    /// The order is the one <c>MemberPlacementAnalyzer</c> reports pairs in, so the binder names the same two
    /// attributes as the first diagnostic for a member that has more than two.
    /// </remarks>
    internal enum XmlMemberPlacement
    {

        /// <summary>
        /// <c>[XmlExtensionData]</c>: the member holds the attributes and child elements no other member maps.
        /// </summary>
        ExtensionData,

        /// <summary>
        /// <c>[XmlMixed]</c>: the member holds the text and child elements of its element, in document order.
        /// </summary>
        Mixed,

        /// <summary>
        /// <c>[XmlText]</c> or <c>[XmlCData]</c>: the member is the text of its element.
        /// </summary>
        Text,

        /// <summary>
        /// <c>[XmlAttribute]</c>: the member is an attribute of its element.
        /// </summary>
        Attribute,

        /// <summary>
        /// <c>[XmlElement]</c> or <c>[XmlElement&lt;T&gt;]</c>: the member is a child element, and the items of a
        /// collection are child elements with no wrapper.
        /// </summary>
        Element,

        /// <summary>
        /// <c>[XmlArray]</c>: the items of a collection are in a wrapper element.
        /// </summary>
        Wrapper,

        /// <summary>
        /// <c>[XmlArrayItem]</c> or <c>[XmlArrayItem&lt;T&gt;]</c>: the name and type of the items of a collection.
        /// </summary>
        Items,

    }

}
