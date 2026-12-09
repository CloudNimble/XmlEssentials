using System;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies the name and namespace of the document element that a type is serialized as. This class cannot be inherited.
    /// </summary>
    /// <example>
    /// <code>
    /// [XmlRoot("rss")]
    /// public class RssBase
    /// {
    ///     public string? Title { get; set; }
    /// }
    ///
    /// public class Feed : RssBase
    /// {
    /// }
    ///
    /// var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
    ///
    /// // &lt;rss&gt;&lt;Title&gt;News&lt;/Title&gt;&lt;/rss&gt;
    /// XmlSerializer.Serialize(new RssBase { Title = "News" }, options);
    ///
    /// // &lt;Feed&gt;&lt;Title&gt;News&lt;/Title&gt;&lt;/Feed&gt;
    /// XmlSerializer.Serialize(new Feed { Title = "News" }, options);
    /// </code>
    /// A derived type can keep the namespace of its base type's document element with <see cref="InheritNamespace"/>:
    /// <code>
    /// [XmlRoot("rss", Namespace = "urn:news")]
    /// public class NewsBase
    /// {
    ///     public string? Title { get; set; }
    /// }
    ///
    /// [XmlRoot(InheritNamespace = true)]
    /// public class NewsFeed : NewsBase
    /// {
    /// }
    ///
    /// // &lt;NewsFeed xmlns="urn:news"&gt;&lt;Title&gt;News&lt;/Title&gt;&lt;/NewsFeed&gt;
    /// XmlSerializer.Serialize(new NewsFeed { Title = "News" }, options);
    /// </code>
    /// </example>
    /// <remarks>
    /// The attribute names only the type it is applied to. A derived type is named for itself, by its own
    /// <see cref="XmlRootAttribute"/> or by its type name, as <c>System.Xml.Serialization.XmlSerializer</c> names it,
    /// and its document element is in <see cref="XmlSerializerOptions.DefaultNamespace"/> unless its own attribute sets
    /// <see cref="Namespace"/> or <see cref="InheritNamespace"/>.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
    public sealed class XmlRootAttribute : Attribute
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the local name of the document element.
        /// </summary>
        /// <value>
        /// The local name of the document element. If the value is <see langword="null"/> or empty, the name of the type is used,
        /// converted by the element naming policy. The default is <see langword="null"/>.
        /// </value>
        public string? ElementName { get; set; }

        /// <summary>
        /// Gets or sets a value that indicates whether the document element takes the namespace of the base type's
        /// document element.
        /// </summary>
        /// <value>
        /// <see langword="true"/> to put the document element in the namespace of the base type's document element;
        /// <see langword="false"/> to put it in <see cref="Namespace"/>, or in <see cref="XmlSerializerOptions.DefaultNamespace"/>
        /// when that is <see langword="null"/>. The default is <see langword="false"/>.
        /// </value>
        /// <remarks>
        /// <para>
        /// The namespace is the one the base type's document element has: the <see cref="Namespace"/> of the base type's
        /// <see cref="XmlRootAttribute"/> when it is not <see langword="null"/>; the namespace of its own base type when
        /// its attribute sets <see cref="InheritNamespace"/> too, and so on up the chain; and otherwise
        /// <see cref="XmlSerializerOptions.DefaultNamespace"/>. A base type with no <see cref="XmlRootAttribute"/> has
        /// <see cref="XmlSerializerOptions.DefaultNamespace"/>, so a namespace further up the chain is not reached through it.
        /// </para>
        /// <para>
        /// Only the namespace is inherited. The local name of the document element is still the type's own:
        /// <see cref="ElementName"/>, or the name of the type converted by the element naming policy.
        /// </para>
        /// <para>
        /// The serializer refuses the type with an <see cref="InvalidOperationException"/> when its metadata is created if the
        /// attribute also sets <see cref="Namespace"/> to a value that is not <see langword="null"/>, an empty string included,
        /// or if the type has no base class to inherit from: a structure, an interface, or a class that derives directly from
        /// <see cref="object"/>. The analyzers in the source generator package report both at compile time, as XMLESS3100 and
        /// XMLESS3101.
        /// </para>
        /// </remarks>
        public bool InheritNamespace { get; set; }

        /// <summary>
        /// Gets or sets the namespace URI of the document element.
        /// </summary>
        /// <value>
        /// The namespace URI of the document element; an empty string for no namespace. If the value is <see langword="null"/>,
        /// the namespace of the base type's document element is used when <see cref="InheritNamespace"/> is <see langword="true"/>,
        /// and <see cref="XmlSerializerOptions.DefaultNamespace"/> otherwise. The default is <see langword="null"/>.
        /// </value>
        public string? Namespace { get; set; }

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlRootAttribute"/> class that uses the name of the type as the document element name.
        /// </summary>
        public XmlRootAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlRootAttribute"/> class with the specified document element name.
        /// </summary>
        /// <param name="elementName">The local name of the document element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="elementName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="elementName"/> is empty or consists only of white-space characters.
        /// </exception>
        public XmlRootAttribute(string elementName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(elementName);
            ElementName = elementName;
        }

        #endregion

    }

}
