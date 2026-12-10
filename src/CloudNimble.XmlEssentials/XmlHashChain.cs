using System;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Keeps a hash index over a stack of entries, such as the reader's namespace bindings or the namespace names it keeps:
    /// a table of buckets that each hold the newest entry that hashes there, and a link from each entry to the next older one
    /// in its bucket.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An entry and the count of entries in use are the only state a reader keeps for the index. An entry at or past the
    /// count is out of use: a lookup passes over it, and taking an entry off the stack changes nothing in the index. That is
    /// what lets a copy of the reader read ahead and be thrown away. The copy adds entries only past the count it was copied
    /// with, and the reader it was copied from passes over them.
    /// </para>
    /// <para>
    /// Every link points to an older entry, so a chain always ends. When an entry is reused, <see cref="Link"/> first drops
    /// every entry from that one on out of the bucket it was in and the bucket it goes to, so no chain reaches it from its
    /// old place.
    /// </para>
    /// </remarks>
    internal static class XmlHashChain
    {

        #region Private Methods

        /// <summary>
        /// Puts entry <paramref name="index"/> at the head of its bucket.
        /// </summary>
        /// <param name="buckets">The buckets: entry index plus one, or zero for an empty bucket. The length is a power of two.</param>
        /// <param name="next">For each entry, the index plus one of the next older entry in its bucket.</param>
        /// <param name="hashes">For each entry, its hash.</param>
        /// <param name="index">The entry, which is the count of entries in use before it.</param>
        /// <param name="hash">The hash of the entry.</param>
        internal static void Link(Span<int> buckets, Span<int> next, Span<int> hashes, int index, int hash)
        {
            var mask = buckets.Length - 1;
            Drop(buckets, next, hashes[index] & mask, index);
            var bucket = hash & mask;
            Drop(buckets, next, bucket, index);
            hashes[index] = hash;
            next[index] = buckets[bucket];
            buckets[bucket] = index + 1;
        }

        /// <summary>
        /// Links entries 0 to <paramref name="count"/> - 1 into empty buckets, oldest first.
        /// </summary>
        /// <param name="buckets">The buckets, which are cleared first.</param>
        /// <param name="next">The links, which are written.</param>
        /// <param name="hashes">The hashes of the entries.</param>
        /// <param name="count">The count of entries in use.</param>
        internal static void Rechain(Span<int> buckets, Span<int> next, ReadOnlySpan<int> hashes, int count)
        {
            buckets.Clear();
            var mask = buckets.Length - 1;
            for (var i = 0; i < count; i++)
            {
                ref var head = ref buckets[hashes[i] & mask];
                next[i] = head;
                head = i + 1;
            }
        }

        /// <summary>
        /// Takes entry <paramref name="index"/> and every newer entry off the head of <paramref name="bucket"/>.
        /// </summary>
        /// <param name="buckets">The buckets.</param>
        /// <param name="next">The links.</param>
        /// <param name="bucket">The bucket.</param>
        /// <param name="index">The oldest entry to take off.</param>
        /// <remarks>
        /// A chain runs from newer entries to older ones, so the entries at <paramref name="index"/> and past it are all at
        /// the head of the chain.
        /// </remarks>
        private static void Drop(Span<int> buckets, ReadOnlySpan<int> next, int bucket, int index)
        {
            while (buckets[bucket] > index)
            {
                buckets[bucket] = next[buckets[bucket] - 1];
            }
        }

        #endregion

    }

}
