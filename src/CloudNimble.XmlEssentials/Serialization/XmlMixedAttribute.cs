using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies that a member holds the mixed content of the element for its containing type: text interleaved with child elements. This class cannot be inherited.
    /// </summary>
    /// <remarks>
    /// The member is a collection of <see cref="XmlMixedContentItem"/>. A type can have one member with this attribute, and
    /// that type cannot also map members to child elements or to text content. A member with this attribute and an
    /// <see cref="XmlTextAttribute"/>, <see cref="XmlCDataAttribute"/>, <see cref="XmlAttributeAttribute"/>,
    /// <see cref="XmlElementAttribute"/>, <see cref="XmlArrayAttribute"/> or <see cref="XmlArrayItemAttribute"/> makes the
    /// serializer throw a <see cref="NotSupportedException"/> when the type is first used.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class XmlMixedAttribute : Attribute
    {
    }

}
