using System;
using System.Collections.Generic;
using System.Text;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Tests the writer's lookups past <see cref="Utf8XmlWriter.NamespaceIndexThreshold"/> bindings and past
    /// <see cref="Utf8XmlWriter.AttributeIndexThreshold"/> attributes, where the writer finds bindings through
    /// <see cref="XmlWriterNamespaceIndex"/> and attributes through a hash table: each must answer what a search would.
    /// </summary>
    [TestClass]
    public class XmlWriterNamespaceIndexTests
    {

        #region Public Methods

        [TestMethod]
        public void Find_PrefixBoundAgain_FindsTheNewestUntilItIsPopped()
        {
            var bindings = new List<XmlWriterNsBinding> { Binding("p", "urn:a"), Binding("q", "urn:b"), Binding("p", "urn:c") };
            var index = new XmlWriterNamespaceIndex(bindings.ToArray());

            index.Find(bindings.ToArray(), "p"u8).Should().Be(2);
            index.Find(bindings.ToArray(), "q"u8).Should().Be(1);
            index.Find(bindings.ToArray(), "r"u8).Should().Be(-1);

            index.Pop(2);
            bindings.RemoveAt(2);
            index.Find(bindings.ToArray(), "p"u8).Should().Be(0);
        }

        [TestMethod]
        public void FindPrefixed_HiddenBindingFirstInItsBucket_IsSkippedAndComesBackWhenThePrefixIsPopped()
        {
            // q and then p bind urn:a; p is bound again to urn:b, which hides the newest binding of urn:a.
            var bindings = new List<XmlWriterNsBinding> { Binding("q", "urn:a"), Binding("p", "urn:a") };
            var index = new XmlWriterNamespaceIndex(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(1);

            bindings.Add(Binding("p", "urn:b"));
            index.Push(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(0);
            index.FindPrefixed(bindings.ToArray(), "urn:b"u8).Should().Be(2);

            index.Pop(2);
            bindings.RemoveAt(2);
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(1);
            index.FindPrefixed(bindings.ToArray(), "urn:b"u8).Should().Be(-1);
        }

        [TestMethod]
        public void FindPrefixed_HiddenBindingBehindANewerOne_IsSkippedAndComesBackInItsPlace()
        {
            // p and then q bind urn:a; p is bound again to urn:b, which hides the older binding of urn:a.
            var bindings = new List<XmlWriterNsBinding> { Binding("p", "urn:a"), Binding("q", "urn:a"), Binding("p", "urn:b") };
            var index = new XmlWriterNamespaceIndex(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(1);

            bindings.Add(Binding("q", "urn:c"));
            index.Push(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(-1);

            index.Pop(3);
            bindings.RemoveAt(3);
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(1);
            index.Pop(2);
            bindings.RemoveAt(2);
            index.Pop(1);
            bindings.RemoveAt(1);
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(0);
        }

        [TestMethod]
        public void FindPrefixed_DefaultNamespaceBoundToTheUri_IsNotAPrefix()
        {
            var bindings = new List<XmlWriterNsBinding> { Binding("", "urn:a") };
            var index = new XmlWriterNamespaceIndex(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(-1);

            bindings.Add(Binding("p", "urn:a"));
            index.Push(bindings.ToArray());
            bindings.Add(Binding("", "urn:a"));
            index.Push(bindings.ToArray());
            index.FindPrefixed(bindings.ToArray(), "urn:a"u8).Should().Be(1);
        }

        [TestMethod]
        public void Push_PastTheCapacity_KeepsEveryAnswer()
        {
            var bindings = new List<XmlWriterNsBinding>();
            var index = new XmlWriterNamespaceIndex([]);
            for (var i = 0; i < 100; i++)
            {
                bindings.Add(Binding($"p{i % 40}", $"urn:{i}"));
                index.Push(bindings.ToArray());
            }

            for (var i = 0; i < 40; i++)
            {
                index.Find(bindings.ToArray(), Encoding.UTF8.GetBytes($"p{i}")).Should().Be(i + 80 < 100 ? i + 80 : i + 40);
            }

            index.FindPrefixed(bindings.ToArray(), "urn:0"u8).Should().Be(-1);
            index.FindPrefixed(bindings.ToArray(), "urn:99"u8).Should().Be(99);
        }

        [TestMethod]
        public void Clear_ForgetsEveryBinding()
        {
            var bindings = new[] { Binding("p", "urn:a") };
            var index = new XmlWriterNamespaceIndex(bindings);

            index.Clear();

            index.Find(bindings, "p"u8).Should().Be(-1);
            index.FindPrefixed(bindings, "urn:a"u8).Should().Be(-1);
        }

        [TestMethod]
        public void Writer_PastTheThreshold_FindsPrefixesByNameAndByUriAsASearchWould()
        {
            var declarations = Declarations(Utf8XmlWriter.NamespaceIndexThreshold + 6, "urn:a");
            XmlWriterHarness.ToXml(writer =>
            {
                writer.WriteStartElement("r");
                Declare(writer, Utf8XmlWriter.NamespaceIndexThreshold + 6, "urn:a");
                writer.WriteStartElement("e");
                writer.WriteNamespaceDeclaration("p0005", "urn:b");
                writer.WriteEmptyElement("p0005", "x", "urn:b");
                writer.WriteEmptyElement("p0003", "x", "urn:a");
                writer.WriteEmptyElement("x", "urn:a");
                writer.WriteEmptyElement("x", "urn:b");
                writer.WriteEmptyElement("x", "urn:c");
                writer.WriteEndElement();
                writer.WriteEmptyElement("p0005", "x", "urn:a");
                writer.WriteEndElement();
            }).Should().Be(
                $"<r{declarations}><e xmlns:p0005=\"urn:b\"><p0005:x/><p0003:x/><p0069:x/><p0005:x/><x xmlns=\"urn:c\"/></e><p0005:x/></r>");
        }

        [TestMethod]
        public void Writer_PastTheThreshold_RawValueSeesOnlyTheBindingsInEffect()
        {
            XmlWriterHarness.ToXml(writer =>
            {
                writer.WriteStartElement("r");
                Declare(writer, Utf8XmlWriter.NamespaceIndexThreshold, "urn:a");
                writer.WriteStartElement("e");
                writer.WriteNamespaceDeclaration("p0000", "urn:b");
                writer.WriteRawValue("<p0000:x/><p0063:y/>"u8);
                writer.WriteEndElement();
                writer.WriteEndElement();
            }).Should().Be($"<r{Declarations(Utf8XmlWriter.NamespaceIndexThreshold, "urn:a")}><e xmlns:p0000=\"urn:b\"><p0000:x/><p0063:y/></e></r>");
        }

        [TestMethod]
        public void Writer_ResetAfterManyBindings_StartsWithNone()
        {
            var output = new System.Buffers.ArrayBufferWriter<byte>();
            using var writer = new Utf8XmlWriter(output, new XmlWriterOptions { OmitXmlDeclaration = true });
            writer.WriteStartElement("r");
            Declare(writer, Utf8XmlWriter.NamespaceIndexThreshold + 1, "urn:a");
            writer.WriteEndElement();
            writer.Flush();

            output.ResetWrittenCount();
            writer.Reset(output);
            writer.WriteEmptyElement("p0000", "x", "urn:a");
            writer.Flush();

            Encoding.UTF8.GetString(output.WrittenSpan).Should().Be("<p0000:x xmlns:p0000=\"urn:a\"/>");
        }

        [TestMethod]
        public void DuplicateCheck_PastTheThreshold_FindsTheDuplicate()
        {
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                for (var i = 0; i < Utf8XmlWriter.AttributeIndexThreshold + 4; i++)
                {
                    writer.WriteAttributeString($"a{i}", "v");
                }

                writer.WriteAttributeString("a3", "again");
            }).Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DuplicateCheck_PastTheThresholdTwoPrefixesOfOneUri_FindsTheDuplicate()
        {
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                writer.WriteNamespaceDeclaration("p", "urn:a");
                writer.WriteNamespaceDeclaration("q", "urn:a");
                for (var i = 0; i < Utf8XmlWriter.AttributeIndexThreshold; i++)
                {
                    writer.WriteAttributeString($"a{i}", "v");
                }

                writer.WriteAttributeString("p", "x", "urn:a", "1");
                writer.WriteAttributeString("q", "x", "urn:a", "2");
            }).Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DuplicateCheck_TableGrowsWithinATag_StillFindsTheFirstAttribute()
        {
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                for (var i = 0; i < 100; i++)
                {
                    writer.WriteAttributeString($"a{i}", "v");
                }

                writer.WriteAttributeString("a0", "again");
            }).Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DuplicateCheck_OneLocalNameInManyNamespacesOnTwoTags_WritesEveryAttribute()
        {
            var count = Utf8XmlWriter.AttributeIndexThreshold + 4;
            var expected = new StringBuilder("<r");
            for (var i = 0; i < count; i++)
            {
                expected.Append($" xmlns:p{i}=\"urn:{i}\"");
            }

            expected.Append('>');
            var tag = new StringBuilder("<c");
            for (var i = 0; i < count; i++)
            {
                tag.Append($" p{i}:a=\"{i}\"");
            }

            tag.Append("/>");
            expected.Append(tag).Append(tag).Append("</r>");

            XmlWriterHarness.ToXml(writer =>
            {
                writer.WriteStartElement("r");
                for (var i = 0; i < count; i++)
                {
                    writer.WriteNamespaceDeclaration($"p{i}", $"urn:{i}");
                }

                for (var c = 0; c < 2; c++)
                {
                    writer.WriteStartElement("c");
                    for (var i = 0; i < count; i++)
                    {
                        writer.WriteAttributeString($"p{i}", "a", $"urn:{i}", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }

                    writer.WriteEndElement();
                }

                writer.WriteEndElement();
            }).Should().Be(expected.ToString());
        }

        #endregion

        #region Private Methods

        private static XmlWriterNsBinding Binding(string prefix, string uri)
        {
            return new XmlWriterNsBinding(1, Encoding.UTF8.GetBytes(prefix), Encoding.UTF8.GetBytes(uri));
        }

        private static void Declare(Utf8XmlWriter writer, int count, string uri)
        {
            for (var i = 0; i < count; i++)
            {
                writer.WriteNamespaceDeclaration($"p{i:D4}", uri);
            }
        }

        private static string Declarations(int count, string uri)
        {
            var text = new StringBuilder();
            for (var i = 0; i < count; i++)
            {
                text.Append($" xmlns:p{i:D4}=\"{uri}\"");
            }

            return text.ToString();
        }

        #endregion

    }

}
