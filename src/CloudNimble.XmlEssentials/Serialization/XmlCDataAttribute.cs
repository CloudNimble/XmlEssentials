using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies that a member is serialized as the text content of the element for its containing type, written as a CDATA section. This class cannot be inherited.
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class Reading
    /// {
    ///     [XmlCData]
    ///     public double Value { get; set; }
    /// }
    ///
    /// // &lt;Reading&gt;&lt;![CDATA[1.5]]&gt;&lt;/Reading&gt; in every culture.
    /// var xml = XmlSerializer.Serialize(new Reading { Value = 1.5 });
    /// </code>
    /// </example>
    /// <remarks>
    /// The section holds the text the member would hold with <see cref="XmlTextAttribute"/>: what its converter writes,
    /// in the schema form of the value and whatever the culture of the thread, so it reads back as the same value. A
    /// converter on the member or in <see cref="XmlSerializerOptions.Converters"/> is used as it is for text, and one
    /// that writes markup instead of text makes the serializer throw an <see cref="XmlException"/>. A <c>]]&gt;</c> in
    /// the text is cut between the brackets and the angle bracket, and the adjacent sections read back as one value.
    /// When the member is read, CDATA sections and text in the element are joined, as they are for
    /// <see cref="XmlTextAttribute"/>.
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
