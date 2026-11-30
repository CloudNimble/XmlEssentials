namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// One element a member generated from a schema may hold: an alternative of an <c>xs:choice</c>, an element of a
    /// repeating group, or a member of a substitution group.
    /// </summary>
    /// <param name="Name">The XML name of the element.</param>
    /// <param name="Namespace">
    /// The namespace of the element: a URI, an empty string for no namespace, or <see langword="null"/> when the
    /// element takes the default namespace in scope.
    /// </param>
    /// <param name="ClrTypeName">The fully qualified CLR type of the element's value.</param>
    /// <param name="TypeName">The name of the named complex type of the element, or <see langword="null"/> when it has another type.</param>
    internal sealed record XsdAlternative(string Name, string? Namespace, string ClrTypeName, string? TypeName)
    {

        #region Properties

        /// <summary>
        /// Gets the named complex type the anonymous complex type of the element extends or restricts, or
        /// <see langword="null"/> when the element has a named type, or a type that derives from no named complex type.
        /// </summary>
        internal string? AnonymousBase { get; init; }

        /// <summary>
        /// Gets the nearest named complex type a value of the element is of, or derives from: <see cref="TypeName"/>,
        /// else <see cref="AnonymousBase"/>; <see langword="null"/> when there is none.
        /// </summary>
        internal string? NearestNamedType => TypeName ?? AnonymousBase;

        #endregion

    }

}
