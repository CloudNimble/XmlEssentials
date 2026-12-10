using System;
using System.Collections.Generic;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Performance
{

    /// <summary>
    /// Measures <see cref="XmlSerializer"/> reading dictionaries and sets whose keys share one default hash code, each beside
    /// a control of the same size whose keys do not.
    /// </summary>
    /// <remarks>
    /// The control is the baseline of each category, so the ratio column is how much more the shape costs. The change and its
    /// numbers are recorded in <c>spec/23-optimization.md</c>, and <c>XmlSerializerComplexityTests</c> holds the same shapes,
    /// at a smaller size, to a ratio.
    /// </remarks>
    [MemoryDiagnoser]
    [CategoriesColumn]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
    public class XmlSerializerWorstCaseBenchmarks
    {

        #region Fields

        private string _guids = null!;
        private string _guidsControl = null!;
        private string _longs = null!;
        private string _longsControl = null!;

        #endregion

        #region Public Methods

        /// <summary>
        /// Builds the documents.
        /// </summary>
        [GlobalSetup]
        public void GlobalSetup()
        {
            _longs = Set(40_000, i => ((long)i << 32) | (uint)i);
            _longsControl = Set(40_000, i => (long)i << 20);
            _guids = Dictionary(40_000, i => new Guid(i, (short)i, (short)(i >> 16), 0, 0, 0, 0, 0, 0, 0, 0));
            _guidsControl = Dictionary(40_000, i => new Guid(i, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10));
        }

        /// <summary>
        /// Reads a dictionary of 40,000 <see cref="Guid"/> keys with different default hash codes.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("DictionaryOfGuid")]
        public int GuidsSpread()
        {
            return XmlSerializer.Deserialize<Dictionary<Guid, int>>(_guidsControl)!.Count;
        }

        /// <summary>
        /// Reads a dictionary of 40,000 <see cref="Guid"/> keys whose default hash code is zero.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("DictionaryOfGuid")]
        public int GuidsSharingAHashCode()
        {
            return XmlSerializer.Deserialize<Dictionary<Guid, int>>(_guids)!.Count;
        }

        /// <summary>
        /// Reads a set of 40,000 <see cref="long"/> items with different default hash codes.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("SetOfLong")]
        public int LongsSpread()
        {
            return XmlSerializer.Deserialize<HashSet<long>>(_longsControl)!.Count;
        }

        /// <summary>
        /// Reads a set of 40,000 <see cref="long"/> items whose default hash code is zero.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("SetOfLong")]
        public int LongsSharingAHashCode()
        {
            return XmlSerializer.Deserialize<HashSet<long>>(_longs)!.Count;
        }

        #endregion

        #region Private Methods

        private static string Dictionary(int count, Func<int, Guid> key)
        {
            var xml = new StringBuilder("<DictionaryOfGuidInt32>");
            for (var i = 1; i <= count; i++)
            {
                xml.Append("<Key>").Append(key(i)).Append("</Key><Value>").Append(i).Append("</Value>");
            }

            return xml.Append("</DictionaryOfGuidInt32>").ToString();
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

        #endregion

    }

}
