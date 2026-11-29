using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies that a member is serialized as the text content of the element for its containing type, written as a CDATA section. This class cannot be inherited.
    /// </summary>
    /// <remarks>
    /// The member must have a simple type: a type with a built-in value converter, an enumeration, or the nullable form of
    /// either. A type can map one member with this attribute or <see cref="XmlTextAttribute"/>, and that type cannot also
    /// map members to child elements. A member with this attribute and an <see cref="XmlAttributeAttribute"/>,
    /// <see cref="XmlElementAttribute"/>, <see cref="XmlArrayAttribute"/>, <see cref="XmlArrayItemAttribute"/> or
    /// <see cref="XmlMixedAttribute"/> makes the serializer throw a <see cref="NotSupportedException"/> when the type is
    /// first used.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class XmlCDataAttribute : Attribute
    {
    }

}
