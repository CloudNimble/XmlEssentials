using System;
using System.Buffers;
using System.Diagnostics;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Holds the writer's cost to the size of what it writes for documents shaped to make it do more work per byte: prefixes
    /// looked up past thousands of bindings, a namespace looked up by URI past bindings that hide it, attributes that share
    /// a local name across namespaces, raw XML checked under thousands of bindings, and names whose short prefix stands for
    /// a long namespace URI.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each test writes a worst-case document and a control in the same process, takes the best of several writes of each,
    /// and holds the ratio of the two below a bound, as <see cref="Utf8XmlReaderComplexityTests"/> does for the reader. The
    /// control is a document of the same shape and size that does not make the writer do the extra work or, where the work
    /// grows honestly with the input, the same document with a quarter of it, so that a cost that grows with the square of the
    /// input shows. Before the change recorded in <c>spec/23-optimization.md</c>, each ratio was well past its bound.
    /// </para>
    /// <para>
    /// <c>XmlWriterWorstCaseBenchmarks</c> in the Performance project measures the same shapes at full size.
    /// </para>
    /// </remarks>
    [TestClass]
    public class XmlWriterComplexityTests
    {

        #region Fields

        /// <summary>
        /// How many times slower than its control a worst-case document may write.
        /// </summary>
        private const double MaxRatio = 4;

        /// <summary>
        /// How many times each document is written. The best time of each is compared, and the best of twenty is reached
        /// only once the runtime has finished compiling the writer's optimized code.
        /// </summary>
        private const int Trials = 20;

        #endregion

        #region Public Methods

        [TestMethod]
        public void DuplicateCheck_ManyAttributesWithOneLocalNameInManyNamespaces_WritesAsFastAsDistinctNames()
        {
            // Children carry 499 attributes named p000:a to p498:a, in namespaces whose names differ only in their last bytes.
            using var worstCase = XmlDocument.Parse(Attributes(uriLength: 2048, children: 20, sameLocalName: true));
            using var control = XmlDocument.Parse(Attributes(uriLength: 2048, children: 20, sameLocalName: false));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void DuplicateCheck_FewAttributesWithOneLocalNameInNamespacesWithLongNames_WritesAsFastAsDistinctNames()
        {
            // A start tag with fewer than 16 attributes compares every pair with one local name, so each pair must not read
            // the URIs, which share all but their last bytes.
            using var worstCase = XmlDocument.Parse(FewAttributes(uriLength: 262_144, children: 1000, sameLocalName: true));
            using var control = XmlDocument.Parse(FewAttributes(uriLength: 262_144, children: 1000, sameLocalName: false));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void LongNamespace_AttributesNamedWithAShortPrefix_WriteAsFastAsInAShortNamespace()
        {
            // One prefix is bound to a 256 KB URI and another to a short one; each child carries an attribute with one of them.
            using var worstCase = XmlDocument.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: true, attribute: true));
            using var control = XmlDocument.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: false, attribute: true));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void LongNamespace_ElementsNamedWithAShortPrefix_WriteAsFastAsInAShortNamespace()
        {
            using var worstCase = XmlDocument.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: true, attribute: false));
            using var control = XmlDocument.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: false, attribute: false));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void LongNamespace_NodesNamedWithAShortPrefix_WriteAsFastAsInAShortNamespace()
        {
            // The tree is made in full first, so every node writes itself rather than the document it came from.
            var worstCase = Materialize(XmlNode.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: true, attribute: true)));
            var control = Materialize(XmlNode.Parse(LongNamespace(uriLength: 262_144, children: 4000, useLong: false, attribute: true)));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void PrefixByUri_EveryPrefixOfTheUriHiddenFurtherIn_WritesAsFastAsAUriNeverBound()
        {
            // A thousand prefixes are bound to urn:a and bound again to urn:b one element further in, so a lookup of urn:a
            // finds a thousand bindings of it, none of them in effect. The control names urn:c, which is not bound at all;
            // both declare the default namespace on every element.
            AssertComparable(() => WriteByUri(prefixes: 1000, elements: 2000, hidden: true), () => WriteByUri(prefixes: 1000, elements: 2000, hidden: false));
        }

        [TestMethod]
        public void PrefixLookup_PrefixesDeclaredUnderThousandsOfBindings_WriteAsFastAsThoseDeclaredLast()
        {
            // Sixteen nested elements declare 900 prefixes each. The children take turns with prefixes declared by the
            // outermost element, under 14,400 bindings, or, in the control, use one declared by the innermost one.
            using var worstCase = XmlDocument.Parse(Bindings(levels: 16, children: 4000, useOutermost: true));
            using var control = XmlDocument.Parse(Bindings(levels: 16, children: 4000, useOutermost: false));

            AssertComparable(() => Write(worstCase), () => Write(control));
        }

        [TestMethod]
        public void RawValue_FourTimesTheBindingsInScope_CostAboutFourTimesAsMuch()
        {
            // A raw value is checked in a document that declares every binding in effect, so the check grows with the
            // bindings. Finding which bindings are in effect must not grow with their square.
            AssertComparable(() => WriteRaw(bindings: 1600), () => WriteRaw(bindings: 400), maxRatio: 8);
        }

        #endregion

        #region Private Methods

        private static void AssertComparable(Func<int> worstCase, Func<int> control, double maxRatio = MaxRatio)
        {
            // The two are written in turn, so the runtime's move to optimized code, and whatever else the machine is doing,
            // falls on both alike.
            var worstCaseTime = long.MaxValue;
            var controlTime = long.MaxValue;
            for (var i = 0; i < Trials; i++)
            {
                worstCaseTime = Math.Min(worstCaseTime, Time(worstCase));
                controlTime = Math.Min(controlTime, Time(control));
            }

            var ratio = (double)worstCaseTime / controlTime;

            ratio.Should().BeLessThan(maxRatio,
                "the worst-case document took {0:F1} ms and its control {1:F1} ms",
                worstCaseTime * 1000.0 / Stopwatch.Frequency, controlTime * 1000.0 / Stopwatch.Frequency);
        }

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
        /// Builds <paramref name="levels"/> nested elements that each declare 900 prefixes, and children named with prefixes
        /// of the outermost element, taking turns, or with one prefix of the innermost element. Every prefix has the same
        /// length, so the two documents are the same size.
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

        /// <summary>
        /// Builds a document element that declares fifteen prefixes, whose URIs share all but their last bytes, and children
        /// that each carry an attribute in every one of those namespaces.
        /// </summary>
        private static byte[] FewAttributes(int uriLength, int children, bool sameLocalName)
        {
            var common = new string('u', uriLength);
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
        /// Builds a document element that binds <c>a</c> to a long URI and <c>b</c> to a short one, and children named with
        /// one of them, or carrying an attribute named with one of them. The two documents are the same size.
        /// </summary>
        private static byte[] LongNamespace(int uriLength, int children, bool useLong, bool attribute)
        {
            var xml = new StringBuilder($"<r xmlns:a=\"{new string('u', uriLength)}\" xmlns:b=\"urn:b\">");
            var prefix = useLong ? "a" : "b";
            for (var i = 0; i < children; i++)
            {
                xml.Append(attribute ? $"<x {prefix}:y=\"\"/>" : $"<{prefix}:x/>");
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

        private static long Time(Func<int> write)
        {
            var start = Stopwatch.GetTimestamp();
            write();
            return Stopwatch.GetTimestamp() - start;
        }

        private static int Write(XmlDocument document)
        {
            var output = new ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(output);
            document.WriteTo(writer);
            writer.Flush();
            return output.WrittenCount;
        }

        private static int Write(XmlNode node)
        {
            var output = new ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(output);
            node.WriteTo(writer);
            writer.Flush();
            return output.WrittenCount;
        }

        /// <summary>
        /// Binds <paramref name="prefixes"/> prefixes to <c>urn:a</c>, binds each of them again to <c>urn:b</c> one element
        /// further in, and writes elements named by the URI that is hidden, or by one that was never bound.
        /// </summary>
        private static int WriteByUri(int prefixes, int elements, bool hidden)
        {
            var output = new ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(output);
            writer.WriteStartElement("r");
            for (var i = 0; i < prefixes; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:a");
            }

            writer.WriteStartElement("e");
            for (var i = 0; i < prefixes; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", "urn:b");
            }

            var uri = hidden ? "urn:a" : "urn:c";
            for (var i = 0; i < elements; i++)
            {
                writer.WriteEmptyElement("x", uri);
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.Flush();
            return output.WrittenCount;
        }

        /// <summary>
        /// Binds half of <paramref name="bindings"/> prefixes on an outer element and binds them again on an inner one, and
        /// writes raw values in it, each checked with the bindings in effect.
        /// </summary>
        private static int WriteRaw(int bindings)
        {
            var output = new ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(output);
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

            for (var i = 0; i < 20; i++)
            {
                writer.WriteRawValue("<p0000:x/>"u8);
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.Flush();
            return output.WrittenCount;
        }

        #endregion

    }

}
