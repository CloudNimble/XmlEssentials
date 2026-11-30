using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies that a member is serialized as a child element, and optionally sets the name, namespace, order, or nillability of that element.
    /// </summary>
    /// <remarks>
    /// A member that carries more than one <see cref="XmlElementAttribute{T}"/> holds a choice of elements: each
    /// element name stands for a type. A value is written under the element of its type, and an element is read
    /// as the type of its name. On a collection, each item is written under the element of its own type, in the
    /// order of the collection. A value of the member's own type is written under the member's name. A member with
    /// this attribute and an <see cref="XmlAttributeAttribute"/>, <see cref="XmlTextAttribute"/>,
    /// <see cref="XmlCDataAttribute"/>, <see cref="XmlArrayAttribute"/> or <see cref="XmlMixedAttribute"/> makes the
    /// serializer throw a <see cref="NotSupportedException"/> when the type is first used.
    /// <see cref="XmlArrayItemAttribute"/> goes with it.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
    public class XmlElementAttribute : Attribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the local name of the element.
        /// </summary>
        /// <value>
        /// The local name of the element. If the value is <see langword="null"/> or empty, the member name is used,
        /// converted by the element naming policy. The default is <see langword="null"/>.
        /// </value>
        /// <remarks>
        /// An <see cref="XmlPropertyNameAttribute"/> on the same member takes precedence over this property.
        /// </remarks>
        public string? ElementName { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether the element may be marked <c>xsi:nil="true"</c>, as
        /// <c>nillable</c> says on an element declaration of XML Schema.
        /// </summary>
        /// <value>
        /// <see langword="true"/> if the element may be nil; otherwise, <see langword="false"/>. The property reads
        /// <see langword="false"/> until it is set, and only a value that is set counts.
        /// </value>
        /// <example>
        /// <code>
        /// public sealed class Order
        /// {
        ///     // May be absent, and may be nil: the default for a type that can hold null.
        ///     public string? Note { get; set; }
        ///
        ///     // Must be present, and may be nil: &lt;Shipped xsi:nil="true"/&gt; is null.
        ///     public required DateTime? Shipped { get; set; }
        ///
        ///     // May be absent, and is never nil: a null is left out, and &lt;Discount xsi:nil="true"/&gt; is refused.
        ///     [XmlElement(IsNullable = false)]
        ///     public decimal? Discount { get; set; }
        ///
        ///     // Must be present, and is never nil: &lt;Name xsi:nil="true"/&gt; is refused, and so is a null when it is written.
        ///     [XmlElement(IsNullable = false)]
        ///     public required string Name { get; set; }
        /// }
        /// </code>
        /// </example>
        /// <remarks>
        /// <para>
        /// Nil is about the value, and being required is about the element. A member that does not set this property,
        /// required or not, may be nil when its type can hold null (a reference type, <see cref="Nullable{T}"/> or a
        /// collection): <c>xsi:nil</c> is read as null, and a null is written as <c>xsi:nil</c> unless the ignore
        /// condition leaves it out. An empty element is never null: <c>&lt;Name/&gt;</c> is the empty string.
        /// <see langword="required"/> and <see cref="XmlRequiredAttribute"/> say only that the element must be present.
        /// </para>
        /// <para>
        /// Set to <see langword="false"/>, the element is never nil: <c>xsi:nil</c> on it is an <see cref="XmlException"/>,
        /// and a null is left out, whatever the ignore condition. A member that is also required has no document for a
        /// null, which may be neither absent nor nil, so a null is an <see cref="XmlException"/> when it is written.
        /// </para>
        /// <para>
        /// Set to <see langword="true"/>, it states the default, and the member's type must be able to hold null.
        /// </para>
        /// <para>
        /// A member with more than one <see cref="XmlElementAttribute{T}"/> takes the value from every one that sets it,
        /// and they must agree.
        /// </para>
        /// </remarks>
        public bool IsNullable
        {
            get => IsNullableIfSet ?? false;
            set => IsNullableIfSet = value;
        }

        /// <summary>
        /// Gets or sets the namespace URI of the element.
        /// </summary>
        /// <value>
        /// The namespace URI of the element. If the value is <see langword="null"/>, the element is written with an unqualified name,
        /// so it is in the default namespace that is in scope. An empty string puts the element in no namespace.
        /// The default is <see langword="null"/>.
        /// </value>
        /// <remarks>
        /// An element in no namespace is written with <c>xmlns=""</c> where a default namespace is in scope, and
        /// only an element in no namespace is read as the member.
        /// </remarks>
        public string? Namespace { get; set; }

        /// <summary>
        /// Gets or sets the order of the element among the child elements of the containing type.
        /// </summary>
        /// <value>
        /// The order of the element. Lower values are written first, and a negative value is written before the
        /// members that set no order. The default is <c>0</c>.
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
        /// Gets the type that is serialized with <see cref="ElementName"/>.
        /// </summary>
        /// <value>
        /// The type that the element name applies to, or <see langword="null"/> if the type of the member is used.
        /// </value>
        public virtual Type? Type => null;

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
        /// Initializes a new instance of the <see cref="XmlElementAttribute"/> class that uses the member name as the element name.
        /// </summary>
        public XmlElementAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlElementAttribute"/> class with the specified element name.
        /// </summary>
        /// <param name="elementName">The local name of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="elementName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="elementName"/> is empty or consists only of white-space characters.
        /// </exception>
        public XmlElementAttribute(string elementName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(elementName);
            ElementName = elementName;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlElementAttribute"/> class with the specified element name and namespace.
        /// </summary>
        /// <param name="elementName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element, or <see langword="null"/> to write the element with an unqualified name.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="elementName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="elementName"/> is empty or consists only of white-space characters.
        /// </exception>
        public XmlElementAttribute(string elementName, string? namespaceUri)
            : this(elementName)
        {
            Namespace = namespaceUri;
        }

        #endregion

    }

}
