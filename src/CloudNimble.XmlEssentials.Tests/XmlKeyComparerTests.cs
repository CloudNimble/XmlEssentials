using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Tests <see cref="XmlKeyComparer{T}"/>, the comparer of the hash collections the deserializer builds: it keeps the
    /// default equality of each type, hashes equal values alike, spreads values whose default hash codes coincide, and is
    /// given to every kind of hash collection the deserializer creates.
    /// </summary>
    [TestClass]
    public class XmlKeyComparerTests
    {

        #region Public Methods

        [TestMethod]
        public void Instance_EveryCoveredType_IsSet_AndOtherTypesAreNot()
        {
            new object?[]
            {
                XmlKeyComparer<byte>.Instance, XmlKeyComparer<sbyte>.Instance, XmlKeyComparer<short>.Instance,
                XmlKeyComparer<ushort>.Instance, XmlKeyComparer<int>.Instance, XmlKeyComparer<uint>.Instance,
                XmlKeyComparer<long>.Instance, XmlKeyComparer<ulong>.Instance, XmlKeyComparer<nint>.Instance,
                XmlKeyComparer<nuint>.Instance, XmlKeyComparer<char>.Instance, XmlKeyComparer<bool>.Instance,
                XmlKeyComparer<Int128>.Instance, XmlKeyComparer<UInt128>.Instance, XmlKeyComparer<Half>.Instance,
                XmlKeyComparer<float>.Instance, XmlKeyComparer<double>.Instance, XmlKeyComparer<decimal>.Instance,
                XmlKeyComparer<Guid>.Instance, XmlKeyComparer<DateTime>.Instance, XmlKeyComparer<DateTimeOffset>.Instance,
                XmlKeyComparer<TimeSpan>.Instance, XmlKeyComparer<DateOnly>.Instance, XmlKeyComparer<TimeOnly>.Instance,
                XmlKeyComparer<DayOfWeek>.Instance,
            }.Should().NotContainNulls();

            XmlKeyComparer<string>.Instance.Should().BeNull();
            XmlKeyComparer<XmlName>.Instance.Should().BeNull();
            XmlKeyComparer<Version>.Instance.Should().BeNull();
        }

        [TestMethod]
        public void GetHashCode_EqualValuesWithDifferentBits_HashAlike()
        {
            AssertHashAlike(0.0, -0.0);
            AssertHashAlike(double.NaN, BitConverter.Int64BitsToDouble(unchecked((long)0xFFF8000000000001)));
            AssertHashAlike(0f, -0f);
            AssertHashAlike(float.NaN, BitConverter.Int32BitsToSingle(unchecked((int)0xFFC00001)));
            AssertHashAlike(Half.Zero, Half.NegativeZero);
            AssertHashAlike(Half.NaN, BitConverter.Int16BitsToHalf(unchecked((short)0xFE01)));
            AssertHashAlike(1.0m, 1.00m);
            AssertHashAlike(100m, 100.000m);
            AssertHashAlike(0m, -0.00m);
            AssertHashAlike(new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Local));
            AssertHashAlike(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 9, 7, 0, 0, TimeSpan.FromHours(-5)));
        }

        [TestMethod]
        public void GetHashCode_UnequalValues_KeepTheirEquality()
        {
            var comparer = XmlKeyComparer<decimal>.Instance!;
            comparer.Equals(1.5m, 1.50m).Should().BeTrue();
            comparer.Equals(1.5m, 15m).Should().BeFalse();
            comparer.Equals(-1m, 1m).Should().BeFalse();
            XmlKeyComparer<double>.Instance!.Equals(1.0, 1.5).Should().BeFalse();
        }

        [TestMethod]
        public void GetHashCode_ValuesWhoseDefaultHashCodesAreEqual_AreSpread()
        {
            // Every one of these shares one default hash code, or one bucket of a table of 64 places.
            AssertSpread(Enumerable.Range(1, 1000).Select(i => ((long)i << 32) | (uint)i));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => ((ulong)i << 32) | (uint)i));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => new Guid(i, (short)i, (short)(i >> 16), 0, 0, 0, 0, 0, 0, 0, 0)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => ((Int128)i << 64) | (Int128)i));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => i * 64));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (uint)(i * 64)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (short)(i * 64)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (char)(i * 64)));
            AssertSpread(Enumerable.Range(1, 200).Select(i => (byte)i));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => BitConverter.Int64BitsToDouble(((long)i << 32) | (uint)i)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (float)(i * 64)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (Half)(i * 0.5)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => new decimal(i, i, 0, false, 0)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => new DateTime(((long)i << 32) | (uint)i)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => new DateTimeOffset(((long)i << 32) | (uint)i, TimeSpan.Zero)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => new TimeSpan(((long)i << 32) | (uint)i)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => DateOnly.FromDayNumber(i * 64)));
            AssertSpread(Enumerable.Range(1, 200).Select(i => new TimeOnly(((long)i << 32) | (uint)i)));
            AssertSpread(Enumerable.Range(1, 1000).Select(i => (Shade)(i * 64)));
            XmlKeyComparer<bool>.Instance!.GetHashCode(true).Should().NotBe(XmlKeyComparer<bool>.Instance.GetHashCode(false));
        }

        [TestMethod]
        public void Deserialize_EveryHashCollectionTheSerializerCreates_HasTheComparer()
        {
            var keys = new[] { 1L, 2L, 3L };
            var map = keys.ToDictionary(key => key, key => (int)key);

            RoundTrip(new HashSet<long>(keys)).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            ((HashSet<long>)RoundTrip<ISet<long>>(new HashSet<long>(keys))).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(ImmutableHashSet.CreateRange(keys)).KeyComparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(keys.ToFrozenSet()).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(new ComparerSet(keys)).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(new Dictionary<long, int>(map)).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            ((Dictionary<long, int>)RoundTrip<IDictionary<long, int>>(new Dictionary<long, int>(map))).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(ImmutableDictionary.CreateRange(map)).KeyComparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(map.ToFrozenDictionary()).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);
            RoundTrip(new ConcurrentDictionary<long, int>(map)).Comparer.Should().BeSameAs(XmlKeyComparer<long>.Instance);

            var read = RoundTrip(new Dictionary<long, int>(map));
            read.Should().Equal(map);
        }

        [TestMethod]
        public void Deserialize_KeysWithoutTheComparer_KeepTheDefault()
        {
            RoundTrip(new HashSet<string> { "a", "b" }).Comparer.Should().BeSameAs(EqualityComparer<string>.Default);
            RoundTrip(new Dictionary<string, int> { ["a"] = 1 }).Comparer.Should().BeSameAs(EqualityComparer<string>.Default);
            RoundTrip(new ConcurrentDictionary<string, int>(new Dictionary<string, int> { ["a"] = 1 })).Comparer.Should().BeSameAs(EqualityComparer<string>.Default);
            RoundTrip(new SortedSet<long> { 2, 1 }).Should().Equal(1L, 2L);
            RoundTrip(new PlainSet { 3 }).Should().Equal(3L);
        }

        #endregion

        #region Private Methods

        private static void AssertHashAlike<T>(T left, T right)
        {
            var comparer = XmlKeyComparer<T>.Instance!;
            comparer.Equals(left, right).Should().BeTrue();
            comparer.GetHashCode(left).Should().Be(comparer.GetHashCode(right), "{0} and {1} are equal", left, right);
        }

        private static void AssertSpread<T>(IEnumerable<T> values)
        {
            var comparer = XmlKeyComparer<T>.Instance!;
            var list = values.ToList();
            var buckets = list.Select(value => comparer.GetHashCode(value) & 63).Distinct().Count();

            // A seeded hash fills nearly every one of 64 buckets; the default hash codes put each list in a handful.
            buckets.Should().BeGreaterThan(48, "the values of {0} must not share buckets", typeof(T));
        }

        private static T RoundTrip<T>(T value)
        {
            return XmlSerializer.Deserialize<T>(XmlSerializer.Serialize(value))!;
        }

        #endregion

        #region Test Types

        /// <summary>
        /// An enumeration, whose values compare as their underlying numbers.
        /// </summary>
        public enum Shade
        {
            None,
        }

        /// <summary>
        /// A set of its own that takes an equality comparer.
        /// </summary>
        public sealed class ComparerSet : HashSet<long>
        {
            public ComparerSet()
            {
            }

            public ComparerSet(IEqualityComparer<long>? comparer) : base(comparer)
            {
            }

            public ComparerSet(IEnumerable<long> items) : base(items)
            {
            }
        }

        /// <summary>
        /// A set of its own that takes no equality comparer.
        /// </summary>
        public sealed class PlainSet : HashSet<long>
        {
        }

        #endregion

    }

}
