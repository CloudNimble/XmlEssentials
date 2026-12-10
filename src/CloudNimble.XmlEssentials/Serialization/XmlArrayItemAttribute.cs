using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies the element name, and optionally the type, of the items in a collection member.
    /// </summary>
    /// <remarks>
    /// A collection in a wrapper that carries more than one <see cref="XmlArrayItemAttribute{T}"/> holds a choice
    /// of items: each element name stands for a type, and each item is written under the element of its own type.
    /// The attribute goes with <see cref="XmlArrayAttribute"/> and with <see cref="XmlElementAttribute"/>. A member with
    /// this attribute and an <see cref="XmlAttributeAttribute"/>, <see cref="XmlTextAttribute"/>,
    /// <see cref="XmlCDataAttribute"/> or <see cref="XmlMixedAttribute"/> makes the serializer throw a
    /// <see cref="NotSupportedException"/> when the type is first used.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
    public class XmlArrayItemAttribute : Attribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the local name of the item elements.
        /// </summary>
        /// <value>
        /// The local name of the item elements. If the value is <see langword="null"/> or empty, the name of the item type is used
        /// for a collection wrapped by <see cref="XmlArrayAttribute"/>, converted by the element naming policy, and the member's
        /// element name is used for a collection that is not wrapped. The default is <see langword="null"/>.
        /// </value>
        public string? ElementName { get; set; }

        /// <summary>
        /// Gets or sets the namespace URI of the item elements.
        /// </summary>
        /// <value>
        /// The namespace URI of the item elements. The default is <see langword="null"/>, which writes an item
        /// under its name alone, so it is in the default namespace that is in scope: the namespace of the wrapper
        /// when the wrapper has one. An empty string puts the items in no namespace.
        /// </value>
        /// <remarks>
        /// <para>
        /// The value applies to the items of a collection in a wrapper, which is a member with
        /// <see cref="XmlArrayAttribute"/>. With no wrapper an item is the element of the member, and has the
        /// namespace of the member.
        /// </para>
        /// <para>
        /// The value is used when the items are written. When they are read, every element in the wrapper is an
        /// item, whatever its name and namespace.
        /// </para>
        /// </remarks>
        public string? Namespace { get; set; }

        /// <summary>
        /// Gets the item type that <see cref="ElementName"/> applies to.
        /// </summary>
        /// <value>
        /// The item type, or <see langword="null"/> if the element type of the collection is used.
        /// </value>
        public virtual Type? Type => null;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlArrayItemAttribute"/> class that uses the default item element name.
        /// </summary>
        public XmlArrayItemAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlArrayItemAttribute"/> class with the specified item element name.
        /// </summary>
        /// <param name="elementName">The local name of the item elements.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="elementName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="elementName"/> is empty or consists only of white-space characters.
        /// </exception>
        public XmlArrayItemAttribute(string elementName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(elementName);
            ElementName = elementName;
        }

        #endregion

    }

}
