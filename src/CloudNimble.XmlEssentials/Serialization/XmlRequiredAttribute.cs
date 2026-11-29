using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Indicates that the annotated member must be present in the XML on deserialization. This class cannot be inherited.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This attribute is analogous to <c>JsonRequiredAttribute</c> in <c>System.Text.Json</c>. A member declared with the
    /// C# <see langword="required"/> modifier is required in the same way.
    /// </para>
    /// <para>
    /// A required member must be read. One that <see cref="XmlIgnoreAttribute"/> ignores with
    /// <see cref="XmlIgnoreCondition.Always"/>, or with <see cref="XmlIgnoreCondition.WhenReading"/> when no constructor
    /// parameter fills it, makes the serializer throw an <see cref="InvalidOperationException"/> when the type is first
    /// used, and XMLESS017 is reported when the type is compiled.
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class XmlRequiredAttribute : Attribute
    {
    }

}
