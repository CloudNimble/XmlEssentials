using System;
using System.Numerics;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Finds the writer's namespace bindings by prefix and by namespace URI, so that a lookup costs about the same
    /// however many bindings are in scope.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The writer keeps its bindings on a stack and takes them off in the reverse of the order it put them on. The
    /// index follows each push and each pop. Both kinds of bucket hold their bindings newest first, so a bucket gives
    /// the same answer a search of the stack from the top would. The hashes are <see cref="XmlNameHash"/>, which is
    /// seeded in each process, so names spread over the buckets whatever they are.
    /// </para>
    /// <para>
    /// A prefix bucket holds every binding in scope. The first binding of a prefix found there is the one in effect.
    /// </para>
    /// <para>
    /// A URI bucket holds only the bindings in effect: a binding that a newer binding of its prefix hides is taken out
    /// of its URI bucket when it is hidden, and put back in its place when the newer binding is popped. Because pops come
    /// in the reverse order of pushes, the neighbours it had when it was taken out are its neighbours again by then, so
    /// putting it back restores the bucket exactly. A lookup by URI therefore never walks past hidden bindings: a
    /// document that binds many prefixes to one URI and binds every one of them again further in costs nothing extra.
    /// </para>
    /// </remarks>
    internal sealed class XmlWriterNamespaceIndex
    {

        #region Fields

        /// <summary>
        /// For each binding, the binding of the same prefix it hides, plus one; zero when it hides none.
        /// </summary>
        private int[] _hidden = [];

        /// <summary>
        /// The newest binding in each prefix bucket, plus one; zero for an empty bucket. The length is a power of two.
        /// </summary>
        private int[] _prefixBuckets = [];

        /// <summary>
        /// For each binding, the hash of its prefix.
        /// </summary>
        private int[] _prefixHashes = [];

        /// <summary>
        /// For each binding, the binding pushed before it in its prefix bucket, plus one; zero for none.
        /// </summary>
        private int[] _prefixNext = [];

        /// <summary>
        /// The newest binding in effect in each URI bucket, plus one; zero for an empty bucket. The length is a power of two.
        /// </summary>
        private int[] _uriBuckets = [];

        /// <summary>
        /// For each binding, the hash of its namespace URI.
        /// </summary>
        private int[] _uriHashes = [];

        /// <summary>
        /// For each binding in effect, the next older binding in effect in its URI bucket, plus one; zero for none.
        /// </summary>
        private int[] _uriNext = [];

        /// <summary>
        /// For each binding in effect, the next newer binding in effect in its URI bucket, plus one; zero when it is first.
        /// </summary>
        private int[] _uriPrevious = [];

        #endregion

        #region Constructors

        /// <summary>
        /// Creates the index of the bindings already on the stack.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first.</param>
        internal XmlWriterNamespaceIndex(ReadOnlySpan<XmlWriterNsBinding> bindings)
        {
            Rebuild(bindings, (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(bindings.Length * 2, 16)));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Empties the index, keeping its arrays, for a writer that starts again with no bindings.
        /// </summary>
        internal void Clear()
        {
            _prefixBuckets.AsSpan().Clear();
            _uriBuckets.AsSpan().Clear();
        }

        /// <summary>
        /// Returns the binding in effect for <paramref name="prefix"/>.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first.</param>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        /// <returns>The index of the binding, or -1 when the prefix is not bound.</returns>
        internal int Find(ReadOnlySpan<XmlWriterNsBinding> bindings, ReadOnlySpan<byte> prefix)
        {
            var hash = XmlNameHash.Compute(prefix);
            for (var i = _prefixBuckets[hash & (_prefixBuckets.Length - 1)] - 1; i >= 0; i = _prefixNext[i] - 1)
            {
                if (prefix.SequenceEqual(bindings[i].Prefix))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Returns the newest binding in effect that binds a prefix, not the default namespace, to <paramref name="uri"/>.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first.</param>
        /// <param name="uri">The namespace URI.</param>
        /// <returns>The index of the binding, or -1 when no prefix in effect is bound to the URI.</returns>
        internal int FindPrefixed(ReadOnlySpan<XmlWriterNsBinding> bindings, ReadOnlySpan<byte> uri)
        {
            var hash = XmlNameHash.Compute(uri);
            for (var i = _uriBuckets[hash & (_uriBuckets.Length - 1)] - 1; i >= 0; i = _uriNext[i] - 1)
            {
                var binding = bindings[i];
                if (binding.Prefix.Length > 0 && uri.SequenceEqual(binding.Uri))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Takes the newest binding out of the index, and puts back in effect the binding it hid.
        /// </summary>
        /// <param name="index">The binding, which is the newest in scope.</param>
        internal void Pop(int index)
        {
            _prefixBuckets[_prefixHashes[index] & (_prefixBuckets.Length - 1)] = _prefixNext[index];
            Unlink(index);
            if (_hidden[index] > 0)
            {
                Relink(_hidden[index] - 1);
            }
        }

        /// <summary>
        /// Adds the newest binding to the index, and takes out of effect the binding of its prefix that it hides.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first, ending with the new one.</param>
        internal void Push(ReadOnlySpan<XmlWriterNsBinding> bindings)
        {
            var index = bindings.Length - 1;
            if (index == _prefixHashes.Length)
            {
                // The new binding is linked by the rebuild, as each binding before it is.
                Rebuild(bindings, index * 2);
                return;
            }

            Link(bindings, index);
        }

        /// <summary>
        /// Links binding <paramref name="index"/>, the newest, into its buckets.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first.</param>
        /// <param name="index">The binding, which is the newest in scope.</param>
        private void Link(ReadOnlySpan<XmlWriterNsBinding> bindings, int index)
        {
            var binding = bindings[index];
            var hidden = Find(bindings[..index], binding.Prefix);
            if (hidden >= 0)
            {
                Unlink(hidden);
            }

            _hidden[index] = hidden + 1;
            var prefixHash = XmlNameHash.Compute(binding.Prefix);
            ref var prefixHead = ref _prefixBuckets[prefixHash & (_prefixBuckets.Length - 1)];
            _prefixHashes[index] = prefixHash;
            _prefixNext[index] = prefixHead;
            prefixHead = index + 1;

            var uriHash = binding.UriHash;
            ref var uriHead = ref _uriBuckets[uriHash & (_uriBuckets.Length - 1)];
            _uriHashes[index] = uriHash;
            _uriNext[index] = uriHead;
            _uriPrevious[index] = 0;
            if (uriHead > 0)
            {
                _uriPrevious[uriHead - 1] = index + 1;
            }

            uriHead = index + 1;
        }

        /// <summary>
        /// Makes the arrays hold <paramref name="capacity"/> bindings and links every binding in scope again, oldest first.
        /// </summary>
        /// <param name="bindings">The bindings in scope, oldest first.</param>
        /// <param name="capacity">The number of bindings the arrays hold, a power of two larger than the count.</param>
        private void Rebuild(ReadOnlySpan<XmlWriterNsBinding> bindings, int capacity)
        {
            _prefixBuckets = new int[capacity];
            _prefixHashes = new int[capacity];
            _prefixNext = new int[capacity];
            _hidden = new int[capacity];
            _uriBuckets = new int[capacity];
            _uriHashes = new int[capacity];
            _uriNext = new int[capacity];
            _uriPrevious = new int[capacity];
            for (var i = 0; i < bindings.Length; i++)
            {
                Link(bindings, i);
            }
        }

        /// <summary>
        /// Puts binding <paramref name="index"/> back in its URI bucket, between the neighbours it had when it was taken out.
        /// </summary>
        /// <param name="index">The binding.</param>
        private void Relink(int index)
        {
            var previous = _uriPrevious[index];
            var next = _uriNext[index];
            if (previous == 0)
            {
                _uriBuckets[_uriHashes[index] & (_uriBuckets.Length - 1)] = index + 1;
            }
            else
            {
                _uriNext[previous - 1] = index + 1;
            }

            if (next > 0)
            {
                _uriPrevious[next - 1] = index + 1;
            }
        }

        /// <summary>
        /// Takes binding <paramref name="index"/> out of its URI bucket. Its own links are kept for <see cref="Relink"/>.
        /// </summary>
        /// <param name="index">The binding, which is in effect.</param>
        private void Unlink(int index)
        {
            var previous = _uriPrevious[index];
            var next = _uriNext[index];
            if (previous == 0)
            {
                _uriBuckets[_uriHashes[index] & (_uriBuckets.Length - 1)] = next;
            }
            else
            {
                _uriNext[previous - 1] = next;
            }

            if (next > 0)
            {
                _uriPrevious[next - 1] = previous;
            }
        }

        #endregion

    }

}
