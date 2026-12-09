using System;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Hashes the UTF-8 bytes of names, prefixes, and namespace names for the tables of the reader, the writer, and the DOM.
    /// </summary>
    /// <remarks>
    /// The hash is <see cref="HashCode"/>, whose seed is chosen at random in each process, so no set of different names
    /// keeps falling in one place of a table. Equal bytes always give an equal hash, so two
    /// prefixes bound to one namespace name give their attributes the same namespace hash.
    /// </remarks>
    internal static class XmlNameHash
    {

        #region Fields

        /// <summary>
        /// The hash of no bytes: the namespace of an attribute that has no prefix.
        /// </summary>
        internal static readonly int Empty = Compute([]);

        /// <summary>
        /// The hash of the namespace name that the <c>xml</c> prefix is bound to.
        /// </summary>
        internal static readonly int Xml = Compute(XmlUtf8.Xml);

        /// <summary>
        /// The hash of the namespace name of namespace declarations.
        /// </summary>
        internal static readonly int Xmlns = Compute(XmlUtf8.Xmlns);

        /// <summary>
        /// The hash of the XML Schema instance namespace, of <c>xsi:nil</c>.
        /// </summary>
        internal static readonly int Xsi = Compute(XmlUtf8.Xsi);

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the hash of <paramref name="utf8"/>.
        /// </summary>
        /// <param name="utf8">The bytes.</param>
        /// <returns>The hash, which is the same for equal bytes within a process.</returns>
        internal static int Compute(ReadOnlySpan<byte> utf8)
        {
            var hash = new HashCode();
            hash.AddBytes(utf8);
            return hash.ToHashCode();
        }

        #endregion

    }

}
