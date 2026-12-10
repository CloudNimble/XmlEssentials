using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Holds the deserializer's cost to the size of its input for dictionaries and sets whose keys share one default hash
    /// code.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each test reads a worst-case document and a control of the same size in the same process, takes the best of several
    /// reads of each, and holds the ratio of the two below a bound, as <see cref="XmlWriterComplexityTests"/> does. Before
    /// the change recorded in <c>spec/23-optimization.md</c>, each ratio was well past its bound.
    /// </para>
    /// <para>
    /// <c>XmlSerializerWorstCaseBenchmarks</c> in the Performance project measures the same shapes at full size.
    /// </para>
    /// </remarks>
    [TestClass]
    public class XmlSerializerComplexityTests
    {

        #region Fields

        /// <summary>
        /// How many times slower than its control a worst-case document may read.
        /// </summary>
        private const double MaxRatio = 4;

        /// <summary>
        /// How many times each document is read. The best time of each is compared, and the best of twenty is reached only
        /// once the runtime has finished compiling the serializer's optimized code.
        /// </summary>
        private const int Trials = 20;

        #endregion

        #region Public Methods

        [TestMethod]
        public void Deserialize_DictionaryOfGuidKeysThatShareAHashCode_ReadsAsFastAsOtherKeys()
        {
            // A Guid's default hash code is the exclusive or of its four 32-bit parts, which is zero for every key here.
            var worstCase = Dictionary(10_000, i => new Guid(i, (short)i, (short)(i >> 16), 0, 0, 0, 0, 0, 0, 0, 0));
            var control = Dictionary(10_000, i => new Guid(i, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10));

            AssertComparable(
                () => XmlSerializer.Deserialize<Dictionary<Guid, int>>(worstCase)!.Count,
                () => XmlSerializer.Deserialize<Dictionary<Guid, int>>(control)!.Count);
        }

        [TestMethod]
        public void Deserialize_SetOfLongsThatShareAHashCode_ReadsAsFastAsOtherLongs()
        {
            // A long's default hash code is the exclusive or of its halves, which is zero for every item here.
            var worstCase = Set(20_000, i => ((long)i << 32) | (uint)i);
            var control = Set(20_000, i => (long)i << 20);

            AssertComparable(
                () => XmlSerializer.Deserialize<HashSet<long>>(worstCase)!.Count,
                () => XmlSerializer.Deserialize<HashSet<long>>(control)!.Count);
        }

        #endregion

        #region Private Methods

        private static void AssertComparable(Func<int> worstCase, Func<int> control)
        {
            // The two are read in turn, so the runtime's move to optimized code, and whatever else the machine is doing,
            // falls on both alike.
            var worstCaseTime = long.MaxValue;
            var controlTime = long.MaxValue;
            for (var i = 0; i < Trials; i++)
            {
                worstCaseTime = Math.Min(worstCaseTime, Time(worstCase));
                controlTime = Math.Min(controlTime, Time(control));
            }

            var ratio = (double)worstCaseTime / controlTime;

            ratio.Should().BeLessThan(MaxRatio,
                "the worst-case document took {0:F1} ms and its control {1:F1} ms",
                worstCaseTime * 1000.0 / Stopwatch.Frequency, controlTime * 1000.0 / Stopwatch.Frequency);
        }

        private static string Dictionary(int count, Func<int, Guid> key)
        {
            var map = new Dictionary<Guid, int>();
            for (var i = 1; i <= count; i++)
            {
                map[key(i)] = i;
            }

            return XmlSerializer.Serialize(map);
        }

        private static string Set(int count, Func<int, long> item)
        {
            var xml = new StringBuilder("<ArrayOfLong>");
            for (var i = 1; i <= count; i++)
            {
                xml.Append("<long>").Append(item(i)).Append("</long>");
            }

            return xml.Append("</ArrayOfLong>").ToString();
        }

        private static long Time(Func<int> read)
        {
            var start = Stopwatch.GetTimestamp();
            read();
            return Stopwatch.GetTimestamp() - start;
        }

        #endregion

    }

}
