using System;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// The namespace names and prefixes a reader keeps a copy of: those that are not a slice of its buffer, such as a
    /// namespace name that was decoded or one carried over from a reader state. Each distinct value is kept once.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A binding names a kept value by its position, so a value is never moved or replaced. The table is an object that
    /// every copy of the reader shares: a copy that reads ahead adds to the same table, and what it adds stays valid for the
    /// reader it was copied from.
    /// </para>
    /// <para>
    /// Up to <see cref="Utf8XmlReader.InternIndexThreshold"/> values are found by comparing each. Past that the table keeps a
    /// hash index (<see cref="XmlHashChain"/>), so a document that declares thousands of decoded namespace names costs one
    /// lookup for each, not a comparison with every name before it.
    /// </para>
    /// </remarks>
    internal sealed class XmlInternTable
    {

        #region Fields

        private int[]? _buckets;

        private int[]? _hashes;

        private byte[][] _items = new byte[4][];

        private int[]? _next;

        #endregion

        #region Properties

        /// <summary>
        /// Gets how many values the table holds.
        /// </summary>
        internal int Count { get; private set; }

        /// <summary>
        /// Gets the value at <paramref name="index"/>.
        /// </summary>
        /// <param name="index">The position the value was kept at.</param>
        /// <returns>The value.</returns>
        internal byte[] this[int index] => _items[index];

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the position of the value equal to <paramref name="utf8"/>, or -1.
        /// </summary>
        /// <param name="utf8">The bytes to find.</param>
        /// <param name="hash">The <see cref="XmlNameHash"/> of <paramref name="utf8"/> once the table has an index.</param>
        /// <returns>The position, or -1 when the table does not hold the value.</returns>
        internal int Find(scoped ReadOnlySpan<byte> utf8, int hash)
        {
            if (_buckets is null)
            {
                for (var i = 0; i < Count; i++)
                {
                    if (utf8.SequenceEqual(_items[i]))
                    {
                        return i;
                    }
                }

                return -1;
            }

            // The hash is seeded in each process, so a bucket holds few values, and comparing them is cheaper than keeping
            // a second test in front of the comparison.
            for (var i = _buckets[hash & (_buckets.Length - 1)] - 1; i >= 0; i = _next![i] - 1)
            {
                if (utf8.SequenceEqual(_items[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Returns the position of the value equal to <paramref name="utf8"/>, or -1.
        /// </summary>
        /// <param name="utf8">The bytes to find.</param>
        /// <returns>The position, or -1 when the table does not hold the value.</returns>
        internal int IndexOf(scoped ReadOnlySpan<byte> utf8)
        {
            return Find(utf8, _buckets is null ? 0 : XmlNameHash.Compute(utf8));
        }

        /// <summary>
        /// Returns the position of the value equal to <paramref name="utf8"/>, keeping <paramref name="owned"/> when there is
        /// none.
        /// </summary>
        /// <param name="utf8">The bytes to find.</param>
        /// <param name="owned">An array that holds <paramref name="utf8"/> and is never written to again, or <see langword="null"/> to keep a copy.</param>
        /// <returns>The position of the value.</returns>
        internal int Intern(scoped ReadOnlySpan<byte> utf8, byte[]? owned)
        {
            var hash = _buckets is null ? 0 : XmlNameHash.Compute(utf8);
            var index = Find(utf8, hash);
            if (index >= 0)
            {
                return index;
            }

            index = Count;
            if (index == _items.Length)
            {
                Array.Resize(ref _items, index * 2);
            }

            _items[index] = owned ?? utf8.ToArray();
            Count = index + 1;
            if (_buckets is not null)
            {
                if (index == _hashes!.Length)
                {
                    Array.Resize(ref _hashes, index * 2);
                    Array.Resize(ref _next, index * 2);
                    _hashes[index] = hash;
                    _buckets = new int[index * 2];
                    XmlHashChain.Rechain(_buckets, _next, _hashes, Count);
                }
                else
                {
                    XmlHashChain.Link(_buckets, _next, _hashes, index, hash);
                }
            }
            else if (Count > Utf8XmlReader.InternIndexThreshold)
            {
                var capacity = Utf8XmlReader.InternIndexThreshold * 4;
                _hashes = new int[capacity];
                _next = new int[capacity];
                _buckets = new int[capacity];
                for (var i = 0; i < Count; i++)
                {
                    _hashes[i] = XmlNameHash.Compute(_items[i]);
                }

                XmlHashChain.Rechain(_buckets, _next, _hashes, Count);
            }

            return index;
        }

        #endregion

    }

}
