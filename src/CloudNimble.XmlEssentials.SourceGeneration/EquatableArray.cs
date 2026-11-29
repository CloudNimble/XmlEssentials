using System;
using System.Collections;
using System.Collections.Generic;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// An array that compares by sequence equality for incremental generator caching.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <remarks>
    /// The default value is the empty array: a spec property of this type that no one set holds no items and is equal
    /// to an empty array, instead of failing when it is read.
    /// </remarks>
    internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
        where T : IEquatable<T>
    {

        #region Fields

        private readonly T[]? _values;

        #endregion

        #region Public Properties

        /// <summary>
        /// Gets the number of items.
        /// </summary>
        internal int Length => Values.Length;

        /// <summary>
        /// Gets the item at <paramref name="index"/>.
        /// </summary>
        /// <param name="index">The index.</param>
        internal T this[int index] => Values[index];

        /// <summary>
        /// Gets the items, empty for the default value.
        /// </summary>
        private T[] Values => _values ?? [];

        #endregion

        #region Constructors

        /// <summary>
        /// Creates the array.
        /// </summary>
        /// <param name="values">The items.</param>
        internal EquatableArray(T[] values)
        {
            _values = values;
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public bool Equals(EquatableArray<T> other)
        {
            var values = Values;
            var others = other.Values;
            if (values.Length != others.Length)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (!values[i].Equals(others[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is EquatableArray<T> other && Equals(other);
        }

        /// <inheritdoc />
        public IEnumerator<T> GetEnumerator()
        {
            return ((IEnumerable<T>)Values).GetEnumerator();
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            var hash = 17;
            foreach (var value in Values)
            {
                hash = (hash * 31) + value.GetHashCode();
            }

            return hash;
        }

        /// <inheritdoc />
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion

    }

}
