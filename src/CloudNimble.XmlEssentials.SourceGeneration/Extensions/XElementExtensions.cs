using CloudNimble.XmlEssentials.SourceGeneration;

namespace System.Xml.Linq
{

    /// <summary>
    /// What the schema reader asks of an element of a schema document.
    /// </summary>
    internal static class SourceGeneration_XElementExtensions
    {

        #region Public Methods

        /// <summary>
        /// Returns the value of the attribute of <paramref name="element"/> that has <paramref name="localName"/>
        /// and no namespace.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <param name="localName">The local name of the attribute.</param>
        /// <returns>The value, or null when the element has no such attribute.</returns>
        /// <remarks>
        /// An attribute of the same local name in a namespace is another attribute, and a default namespace
        /// declaration (<c>xmlns</c>) is not an attribute at all (Namespaces in XML 1.0, 3).
        /// </remarks>
        internal static string? Attr(this XElement element, string localName)
        {
            return element.Attribute(localName) is { IsNamespaceDeclaration: false } attribute ? attribute.Value : null;
        }

        /// <summary>
        /// Returns the node a diagnostic about the value of an attribute of <paramref name="element"/> points at: the
        /// attribute that has <paramref name="localName"/> and no namespace.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <param name="localName">The local name of the attribute.</param>
        /// <returns>The attribute.</returns>
        /// <remarks>
        /// A diagnostic about the value of an attribute is made by code that has read that value with
        /// <see cref="Attr"/>, so the element has the attribute.
        /// </remarks>
        internal static XObject AttributeNode(this XElement element, string localName)
        {
            return element.Attribute(localName)!;
        }

        /// <summary>
        /// Returns whether the qualified name in <paramref name="attribute"/> has a prefix that no namespace
        /// declaration in scope binds, so it names nothing (Namespaces in XML 1.0, 5).
        /// </summary>
        /// <param name="element">The element that may have the attribute.</param>
        /// <param name="attribute">The name of an attribute whose value is a qualified name.</param>
        /// <returns><see langword="true"/> when the attribute is present and its prefix is not declared.</returns>
        internal static bool HasUndeclaredPrefix(this XElement element, string attribute)
        {
            return element.TryResolveQName(attribute, out var namespaceName) && namespaceName is null;
        }

        /// <summary>
        /// Returns whether the qualified name in <paramref name="attribute"/> names a component of XML Schema itself.
        /// </summary>
        /// <param name="element">The element that may have the attribute.</param>
        /// <param name="attribute">The name of an attribute whose value is a qualified name.</param>
        /// <returns><see langword="true"/> when the attribute is present and its name is in the XML Schema namespace.</returns>
        internal static bool IsXsdReference(this XElement element, string attribute)
        {
            return element.TryResolveQName(attribute, out var namespaceName) && namespaceName == XsdParser.Xs;
        }

        /// <summary>
        /// Returns whether the whitespace in <paramref name="element"/> is to be kept as it is written.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <returns>
        /// <see langword="true"/> when the nearest <c>xml:space</c> on the element or an element around it is
        /// <c>preserve</c>; <see langword="false"/> when it is <c>default</c> or there is none.
        /// </returns>
        /// <remarks>
        /// <c>xml:space</c> applies to the content of the element it is on and of every element inside it, unless
        /// one of those has an <c>xml:space</c> of its own (XML 1.0, 2.10). The reader refuses a document whose
        /// value is neither <c>default</c> nor <c>preserve</c> once the whitespace around it is removed, so the
        /// value is compared without that whitespace, as the reader compared it.
        /// </remarks>
        internal static bool PreservesSpace(this XElement element)
        {
            for (var current = element; current is not null; current = current.Parent)
            {
                if (current.Attribute(XNamespace.Xml + "space") is { } space)
                {
                    return space.Value.Trim(' ', '\t', '\r', '\n') == "preserve";
                }
            }

            return false;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Finds the namespace the qualified name in <paramref name="attribute"/> is in.
        /// </summary>
        /// <param name="element">The element that may have the attribute.</param>
        /// <param name="attribute">The name of an attribute whose value is a qualified name.</param>
        /// <param name="namespaceName">
        /// Receives the namespace: the one the declarations in scope bind its prefix to, or null when none does;
        /// for a name with no prefix, the default namespace in scope, or an empty string when there is none.
        /// </param>
        /// <returns><see langword="false"/> when the element does not have the attribute.</returns>
        /// <remarks>
        /// A name with no prefix is in the default namespace in scope (Namespaces in XML 1.0, 6.2, which XML Schema
        /// Part 1, 3.15.2.2, applies to QName values). The value is trimmed first, as a QName value is collapsed.
        /// A value that starts with a colon has an empty prefix, which binds nothing, so it is read as having none.
        /// </remarks>
        private static bool TryResolveQName(this XElement element, string attribute, out string? namespaceName)
        {
            namespaceName = null;
            if (element.Attr(attribute) is not { } qname)
            {
                return false;
            }

            var trimmed = qname.Trim();
            var colon = trimmed.IndexOf(':');
            namespaceName = colon > 0
                ? element.GetNamespaceOfPrefix(trimmed.Substring(0, colon))?.NamespaceName
                : element.GetDefaultNamespace().NamespaceName;
            return true;
        }

        #endregion

    }

}
