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
        /// Gets or sets a value that indicates whether the wrapper element may be marked <c>xsi:nil="true"</c>, as
        /// <c>nillable</c> says on an element declaration of XML Schema.
        /// </summary>
        /// <value>
        /// <see langword="true"/> if the wrapper may be nil; otherwise, <see langword="false"/>. The property reads
        /// <see langword="false"/> until it is set, and only a value that is set counts.
        /// </value>
        /// <example>
        /// <code>
        /// public sealed class Order
        /// {
        ///     // Must be present, and may be nil: &lt;Lines xsi:nil="true"/&gt; is null, and &lt;Lines/&gt; is an empty list.
        ///     [XmlArray("Lines")]
        ///     public required List&lt;string&gt;? Lines { get; set; }
        ///
        ///     // Must be present, and is never nil: &lt;Codes xsi:nil="true"/&gt; is refused, and a null is refused when it is written.
        ///     [XmlArray("Codes", IsNullable = false)]
        ///     public required List&lt;int&gt; Codes { get; set; }
        ///
        ///     // May be absent, and is never nil: a null is left out, and &lt;Notes xsi:nil="true"/&gt; is refused.
        ///     [XmlArray("Notes", IsNullable = false)]
        ///     public List&lt;string&gt;? Notes { get; set; }
        /// }
        /// </code>
        /// </example>
        /// <remarks>
        /// <para>
        /// Nil is about the value, and being required is about the element. A wrapper that does not set this property
        /// may be nil, whether or not it is required: <c>xsi:nil</c> is read as a null collection, and a null collection
        /// is written as the wrapper marked <c>xsi:nil</c> unless the ignore condition leaves it out. A wrapper with no
        /// items is an empty collection, never a null one. <see langword="required"/> and
        /// <see cref="XmlRequiredAttribute"/> say only that the wrapper must be present.
        /// </para>
        /// <para>
        /// Set to <see langword="false"/>, the wrapper is never nil: <c>xsi:nil</c> on it is an <see cref="XmlException"/>,
        /// and a null is left out, whatever the ignore condition. A member that is also required has no document for a
        /// null, which may be neither absent nor nil, so a null is an <see cref="XmlException"/> when it is written.
        /// </para>
        /// <para>
        /// Set to <see langword="true"/>, it states the default. The property counts only on a collection, as the rest
        /// of this attribute does.
        /// </para>
        /// </remarks>
        public bool IsNullable
        {
            get => IsNullableIfSet ?? false;
            set => IsNullableIfSet = value;
        }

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
        /// Gets the value that <see cref="IsNullable"/> was set to, or <see langword="null"/> when it was not set.
        /// </summary>
        internal bool? IsNullableIfSet { get; private set; }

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
