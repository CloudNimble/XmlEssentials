using System;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Performance
{

    /// <summary>
    /// Measures <see cref="Utf8XmlReader"/> on documents shaped to make it do more work per byte than an ordinary document,
    /// each beside a control of the same shape and size that does not: attributes that share a local name across namespaces,
    /// prefixes looked up past thousands of bindings, namespace names that have to be decoded, and a document read in blocks
    /// with thousands of bindings in scope.
    /// </summary>
    /// <remarks>
    /// The control is the baseline of each category, so the ratio column is how much more the shape costs. The fix and its
    /// numbers are recorded in <c>spec/18-security.md</c>, and <c>Utf8XmlReaderComplexityTests</c> holds the same shapes, at a
    /// smaller size, to a ratio.
    /// </remarks>
    [MemoryDiagnoser]
    [CategoriesColumn]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
    public class Utf8XmlReaderWorstCaseBenchmarks
    {

        #region Fields

        private const int BlockSize = 4_096;
        private byte[] _decoded = null!;
        private byte[] _decodedControl = null!;
        private byte[] _manyBindings = null!;
        private byte[] _outermostPrefixes = null!;
        private byte[] _innermostPrefixes = null!;
        private byte[] _pairwise = null!;
        private byte[] _pairwiseControl = null!;
        private byte[] _table = null!;
        private byte[] _tableControl = null!;

        #endregion

        #region Public Methods

        /// <summary>
        /// Builds the documents.
        /// </summary>
        [GlobalSetup]
        public void GlobalSetup()
        {
            _table = Attributes(namespaces: 1000, uriLength: 4096, attributesPerChild: 1000, children: 10, sameLocalName: true);
            _tableControl = Attributes(namespaces: 1000, uriLength: 4096, attributesPerChild: 1000, children: 10, sameLocalName: false);
            _pairwise = Attributes(namespaces: 16, uriLength: 1_000_000, attributesPerChild: 16, children: 200, sameLocalName: true);
            _pairwiseControl = Attributes(namespaces: 16, uriLength: 1_000_000, attributesPerChild: 16, children: 200, sameLocalName: false);
            _outermostPrefixes = Bindings(levels: 16, children: 20, useOutermost: true);
            _innermostPrefixes = Bindings(levels: 16, children: 20, useOutermost: false);
            _decoded = DecodedNamespaces(count: 8000, decoded: true);
            _decodedControl = DecodedNamespaces(count: 8000, decoded: false);
            _manyBindings = Bindings(levels: 4, children: 0, useOutermost: true, emptyChildren: 2000);
        }

        /// <summary>
        /// Children with 1000 attributes in different namespaces and with different local names.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("ManyAttributesOneLocalName")]
        public int DistinctLocalNames()
        {
            return Drain(_tableControl);
        }

        /// <summary>
        /// Children with 1000 attributes that share a local name, in namespaces whose 4 KB names differ in their last bytes.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("ManyAttributesOneLocalName")]
        public int OneLocalName()
        {
            return Drain(_table);
        }

        /// <summary>
        /// Children with 16 attributes in different namespaces and with different local names.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("FewAttributesOneLocalName")]
        public int FewDistinctLocalNames()
        {
            return Drain(_pairwiseControl);
        }

        /// <summary>
        /// Children with 16 attributes that share a local name, in namespaces whose 1 MB names differ in their last bytes.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("FewAttributesOneLocalName")]
        public int FewOneLocalName()
        {
            return Drain(_pairwise);
        }

        /// <summary>
        /// Children whose 1000 attributes use prefixes declared by the innermost of 16 elements that declare 1000 each.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("PrefixLookup")]
        public int InnermostPrefixes()
        {
            return Drain(_innermostPrefixes);
        }

        /// <summary>
        /// Children whose 1000 attributes use prefixes declared by the outermost of 16 elements that declare 1000 each.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("PrefixLookup")]
        public int OutermostPrefixes()
        {
            return Drain(_outermostPrefixes);
        }

        /// <summary>
        /// 8000 namespace names written without a character reference.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("DecodedNamespaces")]
        public int PlainNamespaceNames()
        {
            return Drain(_decodedControl);
        }

        /// <summary>
        /// 8000 namespace names written with a character reference, so each is decoded and kept.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("DecodedNamespaces")]
        public int DecodedNamespaceNames()
        {
            return Drain(_decoded);
        }

        /// <summary>
        /// A document with 4000 bindings in scope and 2000 empty children, read in one block.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("ResumedWithManyBindings")]
        public int ManyBindingsWhole()
        {
            return Drain(_manyBindings);
        }

        /// <summary>
        /// The same document read in blocks of 4,096 bytes, each resumed from the state of the last.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("ResumedWithManyBindings")]
        public int ManyBindingsResumed()
        {
            var document = _manyBindings.AsSpan();
            var state = default(XmlReaderState);
            var start = 0;
            var size = BlockSize;
            var count = 0;
            while (true)
            {
                var end = Math.Min(start + size, document.Length);
                var isFinalBlock = end == document.Length;
                var reader = new Utf8XmlReader(document[start..end], isFinalBlock, state);
                while (reader.Read())
                {
                    count++;
                }

                if (isFinalBlock)
                {
                    return count;
                }

                var consumed = (int)reader.BytesConsumed;
                size = consumed == 0 ? size * 2 : BlockSize;
                start += consumed;
                state = reader.CurrentState;
            }
        }

        #endregion

        #region Private Methods

        private static byte[] Attributes(int namespaces, int uriLength, int attributesPerChild, int children, bool sameLocalName)
        {
            var common = new string('u', uriLength);
            var xml = new StringBuilder("<r");
            for (var i = 0; i < namespaces; i++)
            {
                xml.Append($" xmlns:p{i:D4}=\"{common}{i:D4}\"");
            }

            xml.Append('>');
            var child = new StringBuilder("<c");
            for (var i = 0; i < attributesPerChild; i++)
            {
                child.Append(sameLocalName ? $" p{i:D4}:x=\"\"" : $" p{i:D4}:x{i:D4}=\"\"");
            }

            child.Append("/>");
            for (var i = 0; i < children; i++)
            {
                xml.Append(child);
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        private static byte[] Bindings(int levels, int children, bool useOutermost, int emptyChildren = 0)
        {
            var xml = new StringBuilder();
            for (var level = 0; level < levels; level++)
            {
                xml.Append("<e");
                for (var i = 0; i < 1000; i++)
                {
                    xml.Append($" xmlns:q{level * 1000 + i:D5}=\"urn:q\"");
                }

                xml.Append('>');
            }

            var first = useOutermost ? 0 : (levels - 1) * 1000;
            var child = new StringBuilder("<c");
            for (var i = 0; i < 1000; i++)
            {
                child.Append($" q{first + i:D5}:a{i:D3}=\"\"");
            }

            child.Append("/>");
            for (var i = 0; i < children; i++)
            {
                xml.Append(child);
            }

            for (var i = 0; i < emptyChildren; i++)
            {
                xml.Append("<c/>");
            }

            for (var level = 0; level < levels; level++)
            {
                xml.Append("</e>");
            }

            return Encoding.UTF8.GetBytes(xml.ToString());
        }

        private static byte[] DecodedNamespaces(int count, bool decoded)
        {
            var common = new string('u', 200);
            var xml = new StringBuilder();
            var levels = (count + 999) / 1000;
            for (var level = 0; level < levels; level++)
            {
                xml.Append("<e");
                for (var i = level * 1000; i < Math.Min(count, (level + 1) * 1000); i++)
                {
                    xml.Append($" xmlns:q{i:D5}=\"{common}{(decoded ? "&#x75;" : "uuuuuu")}{i:D5}\"");
                }

                xml.Append('>');
            }

            xml.Append("<c/>");
            for (var level = 0; level < levels; level++)
            {
                xml.Append("</e>");
            }

            return Encoding.UTF8.GetBytes(xml.ToString());
        }

        private static int Drain(byte[] xml)
        {
            var reader = new Utf8XmlReader(xml, isFinalBlock: true, default);
            var count = 0;
            while (reader.Read())
            {
                count++;
            }

            return count;
        }

        #endregion

    }

}
