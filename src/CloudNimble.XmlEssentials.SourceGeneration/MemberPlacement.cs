namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Where an attribute of the runtime library puts a property or field in the document, in the order pairs are
    /// reported in.
    /// </summary>
    /// <remarks>
    /// Two placements on one member are refused, except <c>[XmlArrayItem]</c> with <c>[XmlElement]</c> or
    /// <c>[XmlArray]</c>, and the binder names the first two in this order, as the first diagnostic does
    /// (<c>XmlMemberPlacement</c> in the runtime library).
    /// </remarks>
    internal enum MemberPlacement
    {

        /// <summary>
        /// <c>[XmlExtensionData]</c>: the member holds what no other member maps.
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
