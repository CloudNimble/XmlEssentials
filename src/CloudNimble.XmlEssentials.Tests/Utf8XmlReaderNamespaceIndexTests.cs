using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Resolves names with more namespace bindings in scope than the reader searches one by one, where it looks prefixes up
    /// through a hash index, and checks attributes for duplicates by the hash of their namespace names.
    /// </summary>
    /// <remarks>
    /// Every document here is also read in two blocks split at every byte, and with a copy of the reader that reads each
    /// token ahead, so the index is held to the same results when the reader is resumed from a state or copied.
    /// <c>Utf8XmlReaderComplexityTests</c> holds the same paths to the size of their input.
    /// </remarks>
    [TestClass]
    public class Utf8XmlReaderNamespaceIndexTests
    {

        #region Public Methods

        [TestMethod]
        public void ManyBindings_PrefixRedeclaredByInnerElements_ResolvesToTheInnermostBindingInScope()
        {
            // 200 bindings on the document element: past the threshold, and past two growths of the index.
            var xml = Root(200, "xmlns:p5=\"urn:outer\"",
                "<a xmlns:p5=\"urn:inner\"><x p5:k=\"1\"/></a>" +
                "<b p5:k=\"2\"/>" +
                "<c xmlns:p5=\"urn:third\" xmlns:p6=\"urn:also\"><y p5:k=\"3\" p6:k=\"4\"/></c>" +
                "<p5:d/>");

            AssertNames(xml,
                "r urn:none",
                "a urn:none",
                "x urn:none p5:k=urn:inner",
                "b urn:none p5:k=urn:outer",
                "c urn:none",
                "y urn:none p5:k=urn:third p6:k=urn:also",
                "d urn:outer");
        }

        [TestMethod]
        public void ManyBindings_DefaultNamespaceRedeclared_ResolvesUnprefixedNamesToTheInnermostDefault()
        {
            var xml = Root(100, "xmlns=\"urn:default\"",
                "<a/>" +
                "<b xmlns=\"\"><c/></b>" +
                "<d xmlns=\"urn:other\"><e/></d>" +
                "<f/>");

            AssertNames(xml,
                "r urn:default",
                "a urn:default",
                "b ",
                "c ",
                "d urn:other",
                "e urn:other",
                "f urn:default");
        }

        [TestMethod]
        public void ManyBindings_PrefixUndeclaredInXml11_IsUndeclaredInsideAndBoundAfter()
        {
            var bound = Encoding.UTF8.GetBytes("<?xml version=\"1.1\"?>" + Text(100, "", "<a xmlns:p7=\"\"><b/></a><p7:c/>"));
            AssertNames(bound, "r urn:none", "a urn:none", "b urn:none", "c urn:p7");

            var undeclared = Encoding.UTF8.GetBytes("<?xml version=\"1.1\"?>" + Text(100, "", "<a xmlns:p7=\"\"><p7:b/></a>"));
            var act = () => XmlReaderHarness.Drain(undeclared);
            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("Undeclared namespace prefix.");
        }

        [TestMethod]
        public void ManyBindings_UndeclaredPrefix_IsRejected()
        {
            var xml = Root(100, "", "<zz:a/>");

            var act = () => XmlReaderHarness.Drain(xml);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("Undeclared namespace prefix.");
        }

        [TestMethod]
        [DataRow(0, DisplayName = "16 attributes or fewer, compared in pairs")]
        [DataRow(20, DisplayName = "more than 16 attributes, compared through a table")]
        public void DuplicateCheck_OneLocalNameInDifferentNamespaces_IsAccepted(int filler)
        {
            // a in no namespace, in the xmlns namespace, and in urn:p; lang in the xml namespace and in urn:p.
            var attributes = string.Concat(Enumerable.Range(0, filler).Select(i => $" f{i}=\"\""));
            var xml = Encoding.UTF8.GetBytes(
                $"<e xmlns:p=\"urn:p\" xmlns:a=\"urn:a\" a=\"1\" p:a=\"2\" xml:lang=\"en\" p:lang=\"x\"{attributes}/>");

            var reader = new Utf8XmlReader(xml);
            reader.Read().Should().BeTrue();
            var names = new List<string>();
            while (reader.MoveToNextAttribute())
            {
                if (reader.LocalNameSpan[0] is not (byte)'f')
                {
                    names.Add($"{Encoding.UTF8.GetString(reader.LocalNameSpan)}={Encoding.UTF8.GetString(reader.NamespaceUriSpan)}");
                }
            }

            names.Should().Equal(
                "p=http://www.w3.org/2000/xmlns/",
                "a=http://www.w3.org/2000/xmlns/",
                "a=",
                "a=urn:p",
                "lang=http://www.w3.org/XML/1998/namespace",
                "lang=urn:p");
            XmlReaderHarness.MustRead(xml);
        }

        [TestMethod]
        [DataRow(0, DisplayName = "16 attributes or fewer, compared in pairs")]
        [DataRow(20, DisplayName = "more than 16 attributes, compared through a table")]
        public void DuplicateCheck_OneLocalNameUnderTwoPrefixesOfOneLongNamespaceName_IsRejected(int filler)
        {
            var uri = "urn:" + new string('u', 4096);
            var attributes = string.Concat(Enumerable.Range(0, filler).Select(i => $" f{i}=\"\""));
            var xml = $"<e xmlns:p=\"{uri}\" xmlns:q=\"urn:{new string('u', 4096)}\"{attributes} p:x=\"1\" q:x=\"2\"/>";

            var act = () => XmlReaderHarness.Drain(xml);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DecodedNamespaceNames_DeclaredAgain_ResolveToTheSameNames()
        {
            // A namespace name with a character reference is decoded and kept. Past eight kept names they are found
            // through a hash index, and declaring the same names again finds the copies already kept.
            var declarations = string.Concat(Enumerable.Range(0, 20).Select(i => $" xmlns:q{i}=\"urn:&#x71;{i}\""));
            var uses = string.Concat(Enumerable.Range(0, 20).Select(i => $" q{i}:k=\"\""));
            var xml = Encoding.UTF8.GetBytes($"<r{declarations}><a{declarations}{uses}/><b{uses}/></r>");

            // The elements are in no namespace, so each description is the local name, a space, and no namespace name.
            var expected = string.Concat(Enumerable.Range(0, 20).Select(i => $" q{i}:k=urn:q{i}"));
            AssertNames(xml, "r ", "a " + expected, "b " + expected);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reads <paramref name="xml"/> whole, in two blocks split at every byte, and with a copy of the reader reading each
        /// token ahead, and holds the names of each start tag to <paramref name="expected"/> in each read.
        /// </summary>
        private static void AssertNames(byte[] xml, params string[] expected)
        {
            Names(xml).Should().Equal(expected);

            for (var split = 1; split < xml.Length; split++)
            {
                var names = new List<string>();
                var first = new Utf8XmlReader(xml.AsSpan(0, split), false, default);
                AppendNames(ref first, names);
                var second = new Utf8XmlReader(xml.AsSpan((int)first.BytesConsumed), true, first.CurrentState);
                AppendNames(ref second, names);
                names.Should().Equal(expected, "the names must not depend on a split at byte {0}", split);
            }

            var reader = new Utf8XmlReader(xml);
            var read = new List<string>();
            while (true)
            {
                var ahead = reader;
                var more = ahead.Read();
                var expectedName = more && ahead.TokenType is XmlTokenType.StartElement ? Describe(ref ahead) : null;
                reader.Read().Should().Be(more);
                if (!more)
                {
                    break;
                }

                if (reader.TokenType is XmlTokenType.StartElement)
                {
                    var name = Describe(ref reader);
                    name.Should().Be(expectedName, "a token must read the same after a copy of the reader has read it");
                    read.Add(name);
                }
            }

            read.Should().Equal(expected);
        }

        private static void AppendNames(ref Utf8XmlReader reader, List<string> names)
        {
            while (reader.Read())
            {
                if (reader.TokenType is XmlTokenType.StartElement)
                {
                    names.Add(Describe(ref reader));
                }
            }
        }

        /// <summary>
        /// Describes a start tag as its local name, its namespace name, and each prefixed attribute that is not a declaration
        /// with its namespace name.
        /// </summary>
        private static string Describe(ref Utf8XmlReader reader)
        {
            var line = new StringBuilder(Encoding.UTF8.GetString(reader.LocalNameSpan)).Append(' ').Append(Encoding.UTF8.GetString(reader.NamespaceUriSpan));
            while (reader.MoveToNextAttribute())
            {
                var prefix = reader.PrefixSpan;
                if (!prefix.IsEmpty && !prefix.SequenceEqual("xmlns"u8))
                {
                    line.Append(' ').Append(Encoding.UTF8.GetString(prefix)).Append(':').Append(Encoding.UTF8.GetString(reader.LocalNameSpan))
                        .Append('=').Append(Encoding.UTF8.GetString(reader.NamespaceUriSpan));
                }
            }

            reader.MoveToElement();
            return line.ToString();
        }

        private static List<string> Names(byte[] xml)
        {
            var names = new List<string>();
            var reader = new Utf8XmlReader(xml);
            AppendNames(ref reader, names);
            return names;
        }

        /// <summary>
        /// Returns the UTF-8 bytes of the document <see cref="Text"/> builds.
        /// </summary>
        private static byte[] Root(int bindings, string declarations, string content)
        {
            return Encoding.UTF8.GetBytes(Text(bindings, declarations, content));
        }

        /// <summary>
        /// Builds a document element that declares the prefixes <c>p0</c> to <c>p</c><paramref name="bindings"/> - 1, each bound
        /// to <c>urn:p</c> and its number, a default namespace of <c>urn:none</c> unless <paramref name="declarations"/> declares
        /// one, and <paramref name="declarations"/>, around <paramref name="content"/>.
        /// </summary>
        private static string Text(int bindings, string declarations, string content)
        {
            var xml = new StringBuilder("<r");
            if (!declarations.Contains("xmlns=", StringComparison.Ordinal))
            {
                xml.Append(" xmlns=\"urn:none\"");
            }

            for (var i = 0; i < bindings; i++)
            {
                var name = $"xmlns:p{i}=";
                if (!declarations.Contains(name, StringComparison.Ordinal))
                {
                    xml.Append($" {name}\"urn:p{i}\"");
                }
            }

            if (declarations.Length > 0)
            {
                xml.Append(' ').Append(declarations);
            }

            return xml.Append('>').Append(content).Append("</r>").ToString();
        }

        #endregion

    }

}
