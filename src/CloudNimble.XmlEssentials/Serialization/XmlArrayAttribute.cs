using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies that a collection member is serialized as a wrapper element that contains the items. This class cannot be inherited.
    /// </summary>
    /// <remarks>
    /// Without this attribute, the items are written as repeated elements that use the member's element name, with no wrapper.
    /// A member with this attribute and an <see cref="XmlElementAttribute"/>, <see cref="XmlAttributeAttribute"/>,
    /// <see cref="XmlTextAttribute"/>, <see cref="XmlCDataAttribute"/> or <see cref="XmlMixedAttribute"/> makes the
    /// serializer throw a <see cref="NotSupportedException"/> when the type is first used.
    /// <see cref="XmlArrayItemAttribute"/> goes with it.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class XmlArrayAttribute : Attribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the local name of the wrapper element.
        /// </summary>
        /// <value>
        /// The local name of the wrapper element. If the value is <see langword="null"/> or empty, the member name is used,
        /// converted by the element naming policy. The default is <see langword="null"/>.
        /// </value>
        /// <remarks>
        /// An <see cref="XmlPropertyNameAttribute"/> on the same member takes precedence over this property.
        /// </remarks>
        public string? ElementName { get; set; }

        /// <summary>
        /// Gets or sets the namespace URI of the wrapper element.
        /// </summary>
        /// <value>
        /// The namespace URI of the wrapper element. If the value is <see langword="null"/>, the wrapper element is written
        /// with an unqualified name. An empty string puts the wrapper element in no namespace. The default is
        /// <see langword="null"/>.
        /// </value>
        public string? Namespace { get; set; }

        /// <summary>
        /// Gets or sets the order of the wrapper element among the child elements of the containing type.
        /// </summary>
        /// <value>
        /// The order of the wrapper element. Lower values are written first, and a negative value is written before
        /// the members that set no order. The default is <c>0</c>.
        /// </value>
        /// <remarks>
        /// A member that sets no order is ordered as if it set <c>0</c>, and members with the same order keep the
        /// order they are declared in. An <see cref="XmlPropertyOrderAttribute"/> on the same member takes precedence
        /// over this property.
        /// </remarks>
        public int Order
        {
            get => OrderIfSet ?? 0;
            set => OrderIfSet = value;
        }

        /// <summary>
        /// Gets the order that <see cref="Order"/> was set to, or <see langword="null"/> when it was not set.
        /// </summary>
        internal int? OrderIfSet { get; private set; }

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlArrayAttribute"/> class that uses the member name as the wrapper element name.
        /// </summary>
        public XmlArrayAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlArrayAttribute"/> class with the specified wrapper element name.
        /// </summary>
        /// <param name="elementName">The local name of the wrapper element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="elementName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="elementName"/> is empty or consists only of white-space characters.
        /// </exception>
        public XmlArrayAttribute(string elementName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(elementName);
            ElementName = elementName;
        }

        #endregion

    }

}
