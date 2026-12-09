using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// The equality comparer of the dictionaries and sets the deserializer builds for a key type whose default hash codes
    /// coincide for many values: it hashes the whole value with a seed chosen at random in each process.
    /// </summary>
    /// <typeparam name="T">The key or item type.</typeparam>
    /// <remarks>
    /// <para>
    /// <see cref="Dictionary{TKey, TValue}"/> and <see cref="HashSet{T}"/> spread <see cref="string"/> keys with a seeded
    /// hash. The default hash code of a type with more bits than a hash code (<see cref="long"/>, <see cref="Guid"/>,
    /// <see cref="DateTime"/>, <see cref="decimal"/> and others) folds its bits with a fixed function, so any number of
    /// distinct values share one hash code, and a smaller type's hash code is its value, so a run of values can share a
    /// bucket. A document of such keys makes every insert walk one chain: 40,000 <see cref="long"/> keys whose halves are
    /// equal took a second where other keys took 2 ms. Hashing the default hash code again does not help, since equal
    /// inputs give equal outputs, so this comparer hashes the value itself with <see cref="HashCode"/>.
    /// </para>
    /// <para>
    /// Equality is the default equality of the type, and the bits hashed are the ones that equality compares, so equal values
    /// always hash alike: <see cref="DateTime"/> hashes its ticks and not its kind, <see cref="DateTimeOffset"/> its UTC
    /// ticks, a floating-point zero and NaN hash as one value each, and a <see cref="decimal"/> hashes its value without
    /// trailing zeros, so 1.0 and 1.00 hash alike.
    /// </para>
    /// <para>
    /// The deserializer gives the comparer to each hash collection it creates, so the collection keeps it for the keys the
    /// caller adds later too. <see cref="Instance"/> is <see langword="null"/> for every other type: a <see cref="string"/>
    /// is already spread, and a type of the caller's has its own hash code.
    /// </para>
    /// </remarks>
    internal sealed class XmlKeyComparer<T> : IEqualityComparer<T>
    {

        #region Fields

        /// <summary>
        /// The comparer for <typeparamref name="T"/>, or <see langword="null"/> when the type is not one this comparer
        /// covers.
        /// </summary>
        internal static readonly XmlKeyComparer<T>? Instance = IsCovered() ? new XmlKeyComparer<T>() : null;

        #endregion

        #region Constructors

        private XmlKeyComparer()
        {
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public bool Equals(T? x, T? y)
        {
            return EqualityComparer<T>.Default.Equals(x, y);
        }

        /// <inheritdoc />
        public int GetHashCode(T obj)
        {
            if (typeof(T) == typeof(double))
            {
                var value = Unsafe.As<T, double>(ref obj);
                return HashBits(BitConverter.DoubleToInt64Bits(value == 0 ? 0 : double.IsNaN(value) ? double.NaN : value));
            }

            if (typeof(T) == typeof(float))
            {
                var value = Unsafe.As<T, float>(ref obj);
                return HashCode.Combine(BitConverter.SingleToInt32Bits(value == 0 ? 0 : float.IsNaN(value) ? float.NaN : value));
            }

            if (typeof(T) == typeof(Half))
            {
                var value = Unsafe.As<T, Half>(ref obj);
                return HashCode.Combine(BitConverter.HalfToInt16Bits(Half.IsNaN(value) ? Half.NaN : value == Half.Zero ? Half.Zero : value));
            }

            if (typeof(T) == typeof(decimal))
            {
                return HashDecimal(Unsafe.As<T, decimal>(ref obj));
            }

            if (typeof(T) == typeof(DateTime))
            {
                return HashBits(Unsafe.As<T, DateTime>(ref obj).Ticks);
            }

            if (typeof(T) == typeof(DateTimeOffset))
            {
                return HashBits(Unsafe.As<T, DateTimeOffset>(ref obj).UtcTicks);
            }

            if (typeof(T) == typeof(bool))
            {
                return HashCode.Combine(Unsafe.As<T, bool>(ref obj));
            }

            // Every other covered type compares its bits, so all of them are hashed. An enumeration compares its underlying
            // value, which is its bits; TimeSpan, DateOnly and TimeOnly are a single number.
            return Unsafe.SizeOf<T>() switch
            {
                1 => HashCode.Combine(Unsafe.As<T, byte>(ref obj)),
                2 => HashCode.Combine(Unsafe.As<T, ushort>(ref obj)),
                4 => HashCode.Combine(Unsafe.As<T, uint>(ref obj)),
                8 => HashBits(Unsafe.As<T, long>(ref obj)),
                _ => HashBlocks(ref obj),
            };
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns whether <typeparamref name="T"/> is a type whose default hash codes coincide for many values and whose equality
        /// this comparer reproduces.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> for the integer types, <see cref="char"/>, <see cref="bool"/>, the floating-point types,
        /// <see cref="decimal"/>, <see cref="Guid"/>, the date and time types, and enumerations.
        /// </returns>
        private static bool IsCovered()
        {
            return typeof(T) == typeof(byte) || typeof(T) == typeof(sbyte) || typeof(T) == typeof(short) || typeof(T) == typeof(ushort)
                || typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(long) || typeof(T) == typeof(ulong)
                || typeof(T) == typeof(nint) || typeof(T) == typeof(nuint) || typeof(T) == typeof(char) || typeof(T) == typeof(bool)
                || typeof(T) == typeof(Int128) || typeof(T) == typeof(UInt128)
                || typeof(T) == typeof(Half) || typeof(T) == typeof(float) || typeof(T) == typeof(double) || typeof(T) == typeof(decimal)
                || typeof(T) == typeof(Guid) || typeof(T) == typeof(DateTime) || typeof(T) == typeof(DateTimeOffset)
                || typeof(T) == typeof(TimeSpan) || typeof(T) == typeof(DateOnly) || typeof(T) == typeof(TimeOnly)
                || typeof(T).IsEnum;
        }

        /// <summary>
        /// Hashes 64 bits as two 32-bit halves.
        /// </summary>
        private static int HashBits(long bits)
        {
            return HashCode.Combine((uint)bits, (uint)((ulong)bits >> 32));
        }

        /// <summary>
        /// Hashes sixteen bytes, a <see cref="Guid"/>, an <see cref="Int128"/> or a <see cref="UInt128"/>, as four 32-bit blocks.
        /// </summary>
        private static int HashBlocks(ref T obj)
        {
            ref var block = ref Unsafe.As<T, uint>(ref obj);
            return HashCode.Combine(block, Unsafe.Add(ref block, 1), Unsafe.Add(ref block, 2), Unsafe.Add(ref block, 3));
        }

        /// <summary>
        /// Hashes the value of a decimal without its trailing zeros, so that equal values written with different scales hash
        /// alike, and every zero hashes as one.
        /// </summary>
        private static int HashDecimal(decimal value)
        {
            Span<int> bits = stackalloc int[4];
            decimal.GetBits(value, bits);
            var mantissa = ((UInt128)(uint)bits[2] << 64) | ((UInt128)(uint)bits[1] << 32) | (uint)bits[0];
            if (mantissa == 0)
            {
                return HashCode.Combine(0);
            }

            var scale = (bits[3] >> 16) & 0xFF;
            while (scale > 0 && mantissa % 10 == 0)
            {
                mantissa /= 10;
                scale--;
            }

            // Each part is 32 bits: HashCode.Combine takes the hash code of each argument, which folds a 64-bit value.
            return HashCode.Combine((uint)mantissa, (uint)(mantissa >> 32), (uint)(mantissa >> 64), scale, bits[3] < 0);
        }

        #endregion

    }

}
