using System;
using System.Text;
using System.Threading;

namespace CloudNimble.Text.Xml.Nodes
{

    /// <summary>
    /// The name strings of a tree of nodes that is being made: one string for each distinct local name, prefix and
    /// namespace URI, however many nodes carry it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A document repeats a small set of names, and a tree made from it would otherwise hold one string for every
    /// node. The last string made for each of 64 places, chosen by a hash of the bytes, is checked first. Every
    /// other name is found by its bytes in a table (<see cref="XmlInternTable"/>), so a document that names more than
    /// 64 namespaces in turn, or names that share a place, does not make a new string for each element. An element names its namespace with a prefix of a few bytes, so a string
    /// for each element would let a small document that declares long URIs hold far more memory than its size.
    /// </para>
    /// <para>
    /// The strings belong to the tree, not to the document, so a document that no tree is made from carries nothing
    /// for them. Several threads may make parts of one tree at once (<see cref="XmlElementNode"/>), so the table is
    /// changed under a lock, and a place of the first check holds a whole string or none.
    /// </para>
    /// </remarks>
    internal sealed class XmlNameStrings
    {

        #region Fields

        private readonly Lock _gate = new();

        private readonly string?[] _recent = new string?[64];

        private XmlInternTable? _names;

        private string[] _strings = [];

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns a name, a prefix or a namespace URI as a string, giving the same string for the same bytes.
        /// </summary>
        /// <param name="utf8">The UTF-8 bytes.</param>
        /// <returns>The string.</returns>
        internal string Get(ReadOnlySpan<byte> utf8)
        {
            if (utf8.IsEmpty)
            {
                return string.Empty;
            }

            var hash = 2166136261u;
            foreach (var value in utf8)
            {
                hash = (hash ^ value) * 16777619u;
            }

            ref var place = ref _recent[hash & 63];
            if (place is { } kept && Ascii.Equals(utf8, kept))
            {
                return kept;
            }

            var name = Intern(utf8);
            place = name;
            return name;
        }

        /// <summary>
        /// Returns the string kept for <paramref name="utf8"/>, making and keeping it the first time.
        /// </summary>
        /// <param name="utf8">The UTF-8 bytes, which are not empty.</param>
        /// <returns>The string.</returns>
        private string Intern(ReadOnlySpan<byte> utf8)
        {
            lock (_gate)
            {
                _names ??= new XmlInternTable();
                var count = _names.Count;
                var index = _names.Intern(utf8, owned: null);
                if (index == count)
                {
                    if (index == _strings.Length)
                    {
                        Array.Resize(ref _strings, Math.Max(16, index * 2));
                    }

                    _strings[index] = Encoding.UTF8.GetString(utf8);
                }

                return _strings[index];
            }
        }

        #endregion

    }

}
