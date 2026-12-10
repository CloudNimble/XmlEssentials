using System;
using System.Buffers;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;

namespace CloudNimble.XmlEssentials.Performance
{

    /// <summary>
    /// Measures <see cref="Utf8XmlWriter"/>, <see cref="XmlDocument"/> and <see cref="XmlNode"/> on documents shaped to make
    /// them do more work, or hold more memory, per byte than an ordinary document, each beside a control of the same shape
    /// and size that does not: prefixes looked up past thousands of bindings, a namespace looked up by URI past bindings that
    /// hide it, attributes that share a local name across namespaces, raw XML checked under thousands of bindings, and long
    /// namespace names that each element names with a prefix.
    /// </summary>
    /// <remarks>
    /// The control is the baseline of each category, so the ratio column is how much more the shape costs. The fixes and their
    /// numbers are recorded in <c>spec/23-optimization.md</c>, and <c>XmlWriterComplexityTests</c> holds the same shapes, at a
    /// smaller size, to a ratio.
    /// </remarks>
    [MemoryDiagnoser]
    [CategoriesColumn]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
    public class XmlWriterWorstCaseBenchmarks
    {

        #region Fields

        private readonly ArrayBufferWriter<byte> _output = new(1 << 20);
        private XmlDocument _attributes = null!;
        private XmlDocument _attributesControl = null!;
        private byte[] _decoded = null!;
        private byte[] _decodedControl = null!;
        private XmlDocument _fewAttributes = null!;
        private XmlDocument _fewAttributesControl = null!;
        private XmlDocument _innermostPrefixes = null!;
        private XmlDocument _longAttributes = null!;
        private XmlDocument _longAttributesControl = null!;
        private XmlDocument _longElements = null!;
        private XmlDocument _longElementsControl = null!;
        private XmlNode _longNodes = null!;
        private XmlNode _longNodesControl = null!;
        private byte[] _manyNamespaces = null!;
        private byte[] _manyNamespacesControl = null!;
        private XmlDocument _outermostPrefixes = null!;

        #endregion

        #region Public Methods

        /// <summary>
        /// Builds the documents.
        /// </summary>
        [GlobalSetup]
        public void GlobalSetup()
        {
            _outermostPrefixes = XmlDocument.Parse(Bindings(levels: 32, children: 20_000, useOutermost: true));
            _innermostPrefixes = XmlDocument.Parse(Bindings(levels: 32, children: 20_000, useOutermost: false));
            _attributes = XmlDocument.Parse(Attributes(uriLength: 4096, children: 80, sameLocalName: true));
            _attributesControl = XmlDocument.Parse(Attributes(uriLength: 4096, children: 80, sameLocalName: false));
            _decoded = DecodedNamespaces(children: 4000, alternate: true);
            _decodedControl = DecodedNamespaces(children: 4000, alternate: false);
            _manyNamespaces = ManyNamespaces(children: 4000, alternate: true);
            _manyNamespacesControl = ManyNamespaces(children: 4000, alternate: false);
            _longElements = XmlDocument.Parse(LongNamespace(children: 50_000, useLong: true, attribute: false));
            _longElementsControl = XmlDocument.Parse(LongNamespace(children: 50_000, useLong: false, attribute: false));
            _longAttributes = XmlDocument.Parse(LongNamespace(children: 25_000, useLong: true, attribute: true));
            _longAttributesControl = XmlDocument.Parse(LongNamespace(children: 25_000, useLong: false, attribute: true));
            _longNodes = Materialize(XmlNode.Parse(LongNamespace(children: 25_000, useLong: true, attribute: true)));
            _longNodesControl = Materialize(XmlNode.Parse(LongNamespace(children: 25_000, useLong: false, attribute: true)));
            _fewAttributes = XmlDocument.Parse(FewAttributes(children: 200, sameLocalName: true));
            _fewAttributesControl = XmlDocument.Parse(FewAttributes(children: 200, sameLocalName: false));
        }

        /// <summary>
        /// Writes 200 children of 15 attributes with different local names, in namespaces with 1 MB URIs.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("FewAttributesLongNamespaces")]
        public int FewAttributesDistinctNames()
        {
            return Write(_fewAttributesControl);
        }

        /// <summary>
        /// Writes 200 children of 15 attributes that share a local name, in namespaces whose 1 MB URIs differ in their last bytes.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("FewAttributesLongNamespaces")]
        public int FewAttributesOneName()
        {
            return Write(_fewAttributes);
        }

        /// <summary>
        /// Writes 25,000 children that each carry an attribute named with a prefix bound to a short URI.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("LongNamespaceAttributes")]
        public int ShortNamespaceAttributes()
        {
            return Write(_longAttributesControl);
        }

        /// <summary>
        /// Writes 25,000 children that each carry an attribute named with a prefix bound to a 1 MB URI.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("LongNamespaceAttributes")]
        public int LongNamespaceAttributes()
        {
            return Write(_longAttributes);
        }

        /// <summary>
        /// Writes 50,000 children named with a prefix bound to a short URI.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("LongNamespaceElements")]
        public int ShortNamespaceElements()
        {
            return Write(_longElementsControl);
        }

        /// <summary>
        /// Writes 50,000 children named with a prefix bound to a 1 MB URI.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("LongNamespaceElements")]
        public int LongNamespaceElements()
        {
            return Write(_longElements);
        }

        /// <summary>
        /// Writes a tree of 25,000 nodes that each carry an attribute named with a prefix bound to a short URI.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("LongNamespaceNodes")]
        public int ShortNamespaceNodes()
        {
            return Write(_longNodesControl);
        }

        /// <summary>
        /// Writes a tree of 25,000 nodes that each carry an attribute named with a prefix bound to a 1 MB URI.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("LongNamespaceNodes")]
        public int LongNamespaceNodes()
        {
            return Write(_longNodes);
        }

        /// <summary>
        /// Writes children that each carry 499 attributes with different local names in namespaces with 4 KB names.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("ManyAttributesOneLocalName")]
        public int DistinctLocalNames()
        {
            return Write(_attributesControl);
        }

        /// <summary>
        /// Writes children that each carry 499 attributes that share a local name, in namespaces whose 4 KB names differ in
        /// their last bytes.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("ManyAttributesOneLocalName")]
        public int OneLocalName()
        {
            return Write(_attributes);
        }

        /// <summary>
        /// Writes 20,000 children that use the prefix declared last, under 28,800 bindings.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("PrefixLookup")]
        public int InnermostPrefix()
        {
            return Write(_innermostPrefixes);
        }

        /// <summary>
        /// Writes 20,000 children that take turns with 900 prefixes declared by the outermost of 32 elements, under 28,800
        /// bindings.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("PrefixLookup")]
        public int OutermostPrefixes()
        {
            return Write(_outermostPrefixes);
        }

        /// <summary>
        /// Writes 4,000 elements by a namespace URI that no prefix is bound to, so each declares the default namespace.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("PrefixByUri")]
        public int UriNeverBound()
        {
            return WriteByUri(hidden: false);
        }

        /// <summary>
        /// Writes 4,000 elements by namespace URI, where the 1,000 prefixes bound to it are all hidden by bindings further in.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("PrefixByUri")]
        public int PrefixesHidden()
        {
            return WriteByUri(hidden: true);
        }

        /// <summary>
        /// Writes 200 raw values under 400 bindings, half of them hidden.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("RawValueUnderBindings")]
        public int RawValueFewBindings()
        {
            return WriteRaw(bindings: 400);
        }

        /// <summary>
        /// Writes 200 raw values under 1,600 bindings, half of them hidden. Each check declares the bindings in effect again.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("RawValueUnderBindings")]
        public int RawValueManyBindings()
        {
            return WriteRaw(bindings: 1600);
        }

        /// <summary>
        /// Parses 4,000 children in one of two namespaces with 4 KB names written with character references.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("DecodedNamespaces")]
        public int DecodedNamespaceOnce()
        {
            using var document = XmlDocument.Parse(_decodedControl);
            return Count(document);
        }

        /// <summary>
        /// Parses 4,000 children that take turns between two namespaces with 4 KB names written with character references.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("DecodedNamespaces")]
        public int DecodedNamespacesInTurn()
        {
            using var document = XmlDocument.Parse(_decoded);
            return Count(document);
        }

        /// <summary>
        /// Makes the tree of 4,000 children in one of 80 namespaces with 4 KB names.
        /// </summary>
        [Benchmark(Baseline = true)]
        [BenchmarkCategory("NodeNamespaceStrings")]
        public int OneNamespace()
        {
            return Walk(XmlNode.Parse(_manyNamespacesControl));
        }

        /// <summary>
        /// Makes the tree of 4,000 children that take turns among 80 namespaces with 4 KB names.
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("NodeNamespaceStrings")]
        public int NamespacesInTurn()
        {
            return Walk(XmlNode.Parse(_manyNamespaces));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Builds a document element that declares 499 prefixes, whose names share all but their last bytes, and children
        /// that each carry an attribute in every one of those namespaces.
        /// </summary>
        private static byte[] Attributes(int uriLength, int children, bool sameLocalName)
        {
            var common = new string('u', uriLength);
            var xml = new StringBuilder("<r");
            for (var i = 0; i < 499; i++)
            {
                xml.Append($" xmlns:p{i:D3}=\"{common}{i:D3}\"");
            }

            xml.Append('>');
            for (var c = 0; c < children; c++)
            {
                xml.Append("<x");
                for (var i = 0; i < 499; i++)
                {
                    xml.Append(sameLocalName ? $" p{i:D3}:a=\"1\"" : $" p{i:D3}:a{i:D3}=\"1\"");
                }

                xml.Append("/>");
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        /// <summary>
        /// Builds <paramref name="levels"/> nested elements that each declare 900 prefixes, and children named with a
        /// prefix of the outermost element, taking turns, or with one prefix of the innermost element.
        /// </summary>
        private static byte[] Bindings(int levels, int children, bool useOutermost)
        {
            var xml = new StringBuilder();
            for (var level = 0; level < levels; level++)
            {
                xml.Append("<e");
                for (var i = 0; i < 900; i++)
                {
                    xml.Append($" xmlns:p{level:D2}{i:D3}=\"u{level:D2}{i:D3}\"");
                }

                xml.Append('>');
            }

            for (var i = 0; i < children; i++)
            {
                xml.Append(useOutermost ? $"<p00{i % 900:D3}:x/>" : $"<p{levels - 1:D2}000:x/>");
            }

            for (var level = 0; level < levels; level++)
            {
                xml.Append("</e>");
            }

            return Encoding.UTF8.GetBytes(xml.ToString());
        }

        private static int Count(XmlDocument document)
        {
            var count = 0;
            foreach (var _ in document.RootElement.EnumerateChildren())
            {
                count++;
            }

            return count;
        }

        /// <summary>
        /// Builds a document element that binds two prefixes to 4 KB namespace names written with character references, and
        /// children that take turns between them or all use the first.
        /// </summary>
        private static byte[] DecodedNamespaces(int children, bool alternate)
        {
            var a = new StringBuilder();
            var b = new StringBuilder();
            for (var i = 0; i < 4096; i++)
            {
                a.Append("&#x61;");
                b.Append("&#x62;");
            }

            var xml = new StringBuilder($"<r xmlns:a=\"{a}\" xmlns:b=\"{b}\">");
            for (var i = 0; i < children; i++)
            {
                xml.Append(alternate && i % 2 == 1 ? "<b:x/>" : "<a:x/>");
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        /// <summary>
        /// Builds a document element that declares fifteen prefixes, whose 1 MB URIs share all but their last bytes, and
        /// children that each carry an attribute in every one of those namespaces.
        /// </summary>
        private static byte[] FewAttributes(int children, bool sameLocalName)
        {
            var common = new string('u', 1_000_000);
            var xml = new StringBuilder("<r");
            for (var i = 0; i < 15; i++)
            {
                xml.Append($" xmlns:p{i:D2}=\"{common}{i:D2}\"");
            }

            xml.Append('>');
            for (var c = 0; c < children; c++)
            {
                xml.Append("<x");
                for (var i = 0; i < 15; i++)
                {
                    xml.Append(sameLocalName ? $" p{i:D2}:a=\"\"" : $" p{i:D2}:a{i:D2}=\"\"");
                }

                xml.Append("/>");
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        /// <summary>
        /// Builds a document element that binds <c>a</c> to a 1 MB URI and <c>b</c> to a short one, and children named with
        /// one of them, or carrying an attribute named with one of them.
        /// </summary>
        private static byte[] LongNamespace(int children, bool useLong, bool attribute)
        {
            var xml = new StringBuilder($"<r xmlns:a=\"{new string('u', 1_000_000)}\" xmlns:b=\"urn:b\">");
            var prefix = useLong ? "a" : "b";
            for (var i = 0; i < children; i++)
            {
                xml.Append(attribute ? $"<x {prefix}:y=\"\"/>" : $"<{prefix}:x/>");
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        /// <summary>
        /// Builds a document element that binds 80 prefixes to 4 KB namespace names, and children that take turns among
        /// them or all use the first.
        /// </summary>
        private static byte[] ManyNamespaces(int children, bool alternate)
        {
            var common = new string('u', 4000);
            var xml = new StringBuilder("<r");
            for (var i = 0; i < 80; i++)
            {
                xml.Append($" xmlns:p{i:D2}=\"{common}{i:D2}\"");
            }

            xml.Append('>');
            for (var i = 0; i < children; i++)
            {
                xml.Append($"<p{(alternate ? i % 80 : 0):D2}:x/>");
            }

            return Encoding.UTF8.GetBytes(xml.Append("</r>").ToString());
        }

        /// <summary>
        /// Makes every node of a tree, which then writes itself and not the document it was made from.
        /// </summary>
        private static XmlNode Materialize(XmlNode node)
        {
            if (node is XmlElementNode element)
            {
                _ = element.Attributes.Count;
                foreach (var child in element.Children)
                {
                    Materialize(child);
                }
            }

            return node;
        }

        private static int Walk(XmlNode node)
        {
            var count = 1;
            if (node is XmlElementNode element)
            {
                count += element.NamespaceUri?.Length ?? 0;
                foreach (var child in element.Children)
                {
                    count += Walk(child);
                }
            }

            return count;
        }

        private int Write(XmlDocument document)
        {
            _output.ResetWrittenCount();
            using var writer = new Utf8XmlWriter(_output);
            document.WriteTo(writer);
            writer.Flush();
            return _output.WrittenCount;
        }

        private int Write(XmlNode node)
        {
            _output.ResetWrittenCount();
            using var writer = new Utf8XmlWriter(_output);
            node.WriteTo(writer);
            writer.Flush();
            return _output.WrittenCount;
        }

        /// <summary>
        /// Binds 1,000 prefixes to <c>urn:a</c>, binds each of them again to <c>urn:b</c> one element further in, and writes
        /// 4,000 elements named by the URI that is hidden, or by one that was never bound.
        /// </summary>
        private int WriteByUri(bool hidden)
        {
            _output.ResetWrittenCount();
            using var writer = new Utf8XmlWriter(_output);
            writer.WriteStartElement("r");
            for (var i = 0; i < 1000; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:a");
            }

            writer.WriteStartElement("e");
            for (var i = 0; i < 1000; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:b");
            }

            var uri = hidden ? "urn:a" : "urn:c";
            for (var i = 0; i < 4000; i++)
            {
                writer.WriteEmptyElement("x", uri);
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.Flush();
            return _output.WrittenCount;
        }

        /// <summary>
        /// Opens an element with <paramref name="bindings"/> prefixes, each declared twice, once on an outer element and
        /// once on an inner one, and writes 200 raw values in it, each checked with the bindings in effect.
        /// </summary>
        private int WriteRaw(int bindings)
        {
            _output.ResetWrittenCount();
            using var writer = new Utf8XmlWriter(_output);
            writer.WriteStartElement("r");
            for (var i = 0; i < bindings / 2; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:a");
            }

            writer.WriteStartElement("e");
            for (var i = 0; i < bindings / 2; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:b");
            }

            for (var i = 0; i < 200; i++)
            {
                writer.WriteRawValue("<p0000:x/>"u8);
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.Flush();
            return _output.WrittenCount;
        }

        #endregion

    }

}
