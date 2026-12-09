using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Indicates that the annotated member must be present in the XML on deserialization. This class cannot be inherited.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This attribute is analogous to <c>JsonRequiredAttribute</c> in <c>System.Text.Json</c>. A member declared with the
    /// C# <see langword="required"/> modifier is required in the same way. A document that leaves the member's element or
    /// attribute out throws an <see cref="XmlException"/>.
    /// </para>
    /// <para>
    /// Required is about the element or attribute being present, and says nothing about its value: as
    /// <c>required string? Name</c> accepts <c>"Name": null</c> in <c>System.Text.Json</c>, a required element may be
    /// marked <c>xsi:nil="true"</c>, which is read as <see langword="null"/>. Whether an element may be nil is the
    /// <c>IsNullable</c> of <see cref="XmlElementAttribute"/> or <see cref="XmlArrayAttribute"/>, so the two combine:
    /// </para>
    /// <list type="table">
    ///   <listheader><term>Member</term><description>The element</description></listheader>
    ///   <item><term>not required</term><description>may be absent, and may be nil</description></item>
    ///   <item><term>required</term><description>must be present, and may be nil</description></item>
    ///   <item><term>not required, <c>IsNullable = false</c></term><description>may be absent, and is never nil: a null is left out</description></item>
    ///   <item><term>required, <c>IsNullable = false</c></term><description>must be present, and is never nil: a null is refused when it is written</description></item>
    /// </list>
    /// <para>
    /// An attribute or the text of an element has no nil: a required one must be present, and a null is left out.
    /// </para>
    /// <para>
    /// A required member must be read. One that <see cref="XmlIgnoreAttribute"/> ignores with
    /// <see cref="XmlIgnoreCondition.Always"/>, or with <see cref="XmlIgnoreCondition.WhenReading"/> when no constructor
    /// parameter fills it, makes the serializer throw an <see cref="InvalidOperationException"/> when the type is first
    /// used, and XMLESS2100 is reported when the type is compiled.
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class XmlRequiredAttribute : Attribute
    {
    }

}
