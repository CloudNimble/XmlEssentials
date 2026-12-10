using System;
using System.Diagnostics;
using System.Text;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Holds the reader's cost to the size of its input for documents shaped to make it do more work per byte: attributes
    /// that share a local name across namespaces, prefixes looked up past thousands of bindings, namespace names that have
    /// to be decoded, and a document read in blocks with thousands of bindings in scope.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each test reads an adversarial document and a control document in the same process, takes the best of several reads of
    /// each, and holds the ratio of the two below a bound. The control is a document of the same shape and size that does not
    /// make the reader do the extra work, or, where the extra work is honest work such as decoding, the same document with a
    /// quarter of the input, so that a cost that grows with the square of the input shows. A ratio holds on any machine,
    /// configuration, and coverage run, where a time would not. Before the fix recorded in <c>spec/18-security.md</c>, each
    /// ratio was well past its bound.
    /// </para>
    /// <para>
    /// <c>Utf8XmlReaderWorstCaseBenchmarks</c> in the Performance project measures the same shapes at full size.
    /// </para>
    /// </remarks>
    [TestClass]
    public class Utf8XmlReaderComplexityTests
    {

        #region Fields

        /// <summary>
        /// How many times slower than its control an adversarial document may read.
        /// </summary>
        private const double MaxRatio = 4;

        /// <summary>
        /// How many times each document is read. The best time of each is compared, and the best of twenty is reached only
        /// once the runtime has finished compiling the reader's optimized code.
        /// </summary>
        private const int Trials = 20;

        #endregion

        #region Public Methods

        [TestMethod]
        public void DuplicateCheck_ManyAttributesWithOneLocalNameInManyNamespaces_ReadsAsFastAsDistinctNames()
        {
            // A start tag with more than 16 attributes is checked through a hash table. Attributes named p0:x to p999:x
            // share a local name, and their namespace names differ only in their last bytes.
            var adversarial = Attributes(namespaces: 1000, uriLength: 2048, attributesPerChild: 1000, children: 4, sameLocalName: true);
            var control = Attributes(namespaces: 1000, uriLength: 2048, attributesPerChild: 1000, children: 4, sameLocalName: false);

            AssertComparable(adversarial, control);
        }

        [TestMethod]
        public void DuplicateCheck_FewAttributesWithOneLocalNameInNamespacesWithLongNames_ReadsAsFastAsDistinctNames()
        {
            // A start tag with 16 attributes or fewer compares every pair, so each pair must not compare the namespace names.
            var adversarial = Attributes(namespaces: 16, uriLength: 65_536, attributesPerChild: 16, children: 100, sameLocalName: true);
            var control = Attributes(namespaces: 16, uriLength: 65_536, attributesPerChild: 16, children: 100, sameLocalName: false);

            AssertComparable(adversarial, control);
        }

        [TestMethod]
        public void PrefixLookup_PrefixesDeclaredUnderThousandsOfBindings_ReadAsFastAsThoseDeclaredLast()
        {
            // Sixteen nested elements declare a thousand prefixes each. The children use prefixes declared by the
            // outermost element, under 15,000 other bindings, or, in the control, those declared by the innermost one.
            var adversarial = Bindings(levels: 16, children: 10, useOutermost: true);
            var control = Bindings(levels: 16, children: 10, useOutermost: false);

            AssertComparable(adversarial, control);
        }

        [TestMethod]
        public void Interning_FourTimesTheNamespaceNamesThatAreDecoded_CostAboutFourTimesAsMuch()
        {
            // A namespace name with a character reference is decoded, so the reader keeps a copy of it, which it looks up
            // among the copies it already holds. Decoding costs more than slicing, so the control is the same document
            // with a quarter of the names: a lookup that compared each name with those before it would cost sixteen times
            // as much for four times the names.
            var adversarial = DecodedNamespaces(count: 6000, decoded: true);
            var control = DecodedNamespaces(count: 1500, decoded: true);

            AssertComparable(adversarial, control, maxRatio: 8);
        }

        #endregion

        #region Private Methods

        private static void AssertComparable(byte[] adversarial, byte[] control, double maxRatio = MaxRatio)
        {
            // The two are read in turn, so the runtime's move to optimized code, and whatever else the machine is doing,
            // falls on both alike.
            var adversarialTime = long.MaxValue;
            var controlTime = long.MaxValue;
            for (var i = 0; i < Trials; i++)
            {
                adversarialTime = Math.Min(adversarialTime, Time(adversarial));
                controlTime = Math.Min(controlTime, Time(control));
            }

            var ratio = (double)adversarialTime / controlTime;

            ratio.Should().BeLessThan(maxRatio,
                "the adversarial document took {0:F1} ms and its control {1:F1} ms",
                adversarialTime * 1000.0 / Stopwatch.Frequency, controlTime * 1000.0 / Stopwatch.Frequency);
        }

        /// <summary>
        /// Builds a document element that declares <paramref name="namespaces"/> prefixes, whose names share all but their
        /// last bytes, and children that each carry <paramref name="attributesPerChild"/> attributes in those namespaces.
        /// </summary>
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

        /// <summary>
        /// Builds <paramref name="levels"/> nested elements that each declare a thousand prefixes, and children whose
        /// thousand attributes use the prefixes of the outermost element or of the innermost one. Every prefix has the same
        /// length, so the two documents are the same size.
        /// </summary>
        private static byte[] Bindings(int levels, int children, bool useOutermost)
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

            for (var level = 0; level < levels; level++)
            {
                xml.Append("</e>");
            }

            return Encoding.UTF8.GetBytes(xml.ToString());
        }

        /// <summary>
        /// Builds nested elements that declare <paramref name="count"/> prefixes, a thousand to an element, each bound to a
        /// namespace name that is written with a character reference or without one.
        /// </summary>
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

        private static void Drain(byte[] xml)
        {
            var reader = new Utf8XmlReader(xml, isFinalBlock: true, default);
            while (reader.Read())
            {
            }
        }

        private static long Time(byte[] xml)
        {
            var start = Stopwatch.GetTimestamp();
            Drain(xml);
            return Stopwatch.GetTimestamp() - start;
        }

        #endregion

    }

}
