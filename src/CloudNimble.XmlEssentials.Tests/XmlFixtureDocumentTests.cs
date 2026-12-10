using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Real documents from other parsers' test suites (see <c>Fixtures/README.md</c>).
    /// </summary>
    /// <remarks>
    /// The expected counts and SHA-256 digests are in <c>Baselines/FixtureMetrics.txt</c>, which
    /// <see cref="FixtureBaselines.WriteFixtureMetrics(string)"/> writes with an independent reader,
    /// <c>System.Xml.XmlReader</c>, when baselines are generated. A digest covers every element name with its
    /// namespace, every attribute with its namespace and normalized value, or all character data, in document
    /// order. The documents measured are listed in <see cref="FixtureBaselines"/>.
    /// </remarks>
    [TestClass]
    public class XmlFixtureDocumentTests
    {

        #region Fields

        private static readonly XmlReaderOptions ReaderOptions = new()
        {
            CommentHandling = XmlCommentHandling.Allow,
            WhitespaceHandling = XmlWhitespaceHandling.Significant,
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// The rows of <c>Baselines/FixtureMetrics.txt</c>: a fixture path and the metrics the independent reader
        /// reported for it.
        /// </summary>
        public static IEnumerable<object[]> IndependentReaderMetrics()
        {
            var lines = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Baselines", FixtureBaselines.FixtureMetricsFile), Encoding.UTF8)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines is not ["file\telements\tattributes\tcomments\tprocessingInstructions\ttextBytes\tnameDigest\tattributeDigest\ttextDigest", _, ..])
            {
                throw new InvalidDataException(FixtureBaselines.FixtureMetricsFile + " must have its header and at least one row. Regenerate it with 'dotnet breakdance generate'.");
            }

            foreach (var line in lines[1..])
            {
                if (line.Split('\t') is not [var file, var elements, var attributes, var comments, var processingInstructions, var textBytes, var nameDigest, var attributeDigest, var textDigest])
                {
                    throw new InvalidDataException(FixtureBaselines.FixtureMetricsFile + " has a row without nine columns: '" + line + "'.");
                }

                yield return [file, new FixtureMetrics(
                    int.Parse(elements, CultureInfo.InvariantCulture),
                    int.Parse(attributes, CultureInfo.InvariantCulture),
                    int.Parse(comments, CultureInfo.InvariantCulture),
                    int.Parse(processingInstructions, CultureInfo.InvariantCulture),
                    long.Parse(textBytes, CultureInfo.InvariantCulture),
                    nameDigest,
                    attributeDigest,
                    textDigest)];
            }
        }

        [TestMethod]
        [DynamicData(nameof(IndependentReaderMetrics))]
        public void RealDocument_MatchesIndependentReader(string file, FixtureMetrics expected)
        {
            var xml = Read(file);

            Measure(xml).Should().Be(expected, "a single pass over {0} must match the independent reader", file);

            var singlePass = XmlReaderHarness.Tokens(xml, ReaderOptions);
            foreach (var chunkSize in new[] { 1, 7, 251, 4096 })
            {
                if (chunkSize == 1 && xml.Length > 20_000)
                {
                    continue;
                }

                var chunked = XmlReaderHarness.TokensChunked(xml, chunkSize, ReaderOptions);
                chunked.Count.Should().Be(singlePass.Count, "{0} read in {1}-byte chunks must produce the same tokens", file, chunkSize);
                for (var i = 0; i < singlePass.Count; i++)
                {
                    chunked[i].Should().Be(singlePass[i], "token {0} of {1} must not depend on {2}-byte chunks", i, file, chunkSize);
                }
            }

            var rewritten = WriteThroughDocument(xml);
            Measure(rewritten).Should().Be(expected, "{0} written back by XmlDocument.WriteTo must keep its infoset", file);
            WriteThroughDocument(rewritten).AsSpan().SequenceEqual(rewritten).Should().BeTrue("writing {0} a second time must be byte-stable", file);
        }

        [TestMethod]
        [DataRow("quick-xml/opennews_all.rss", "XmlEssentials is UTF-8 only. Declared encoding 'koi8-r' is not supported.")]
        [DataRow("pugixml/latintest_utf8.xml", "XmlEssentials is UTF-8 only. Declared encoding 'iso-8859-1' is not supported.")]
        [DataRow("pugixml/utftest_utf8.xml", "DTD is not allowed.")]
        [DataRow("pugixml/utftest_utf8_bom.xml", "DTD is not allowed.")]
        [DataRow("pugixml/utftest_utf8_nodecl.xml", "DTD is not allowed.")]
        public void RealDocument_OutsideTheSupportedSubset_IsRejected(string file, string message)
        {
            var xml = Read(file);
            string? actual = null;
            try
            {
                XmlReaderHarness.Tokens(xml, ReaderOptions);
            }
            catch (XmlException ex)
            {
                actual = ex.Message;
            }

            actual.Should().Be(message);
            XmlDocument.TryParse(xml, default, out var document).Should().BeFalse();
            document.Should().BeNull();
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Returns the bytes of a fixture file.
        /// </summary>
        /// <param name="relativePath">The path under <c>Fixtures</c>, with forward slashes.</param>
        /// <returns>The file content.</returns>
        internal static byte[] Read(string relativePath)
        {
            return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        /// <summary>
        /// Parses <paramref name="xml"/> into an <see cref="XmlDocument"/> and writes it back out.
        /// </summary>
        /// <param name="xml">The document.</param>
        /// <param name="version">The XML version to write.</param>
        /// <returns>The rewritten bytes.</returns>
        internal static byte[] WriteThroughDocument(ReadOnlySpan<byte> xml, XmlVersion version = XmlVersion.Version10)
        {
            using var document = XmlDocument.Parse(xml, new XmlDocumentOptions
            {
                CommentHandling = XmlCommentHandling.Allow,
                WhitespaceHandling = XmlWhitespaceHandling.Significant,
            });
            var buffer = new ArrayBufferWriter<byte>(xml.Length + 64);
            using var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { NewLine = "\n", OmitXmlDeclaration = true, Version = version });
            document.WriteTo(writer);
            writer.Flush();
            return buffer.WrittenSpan.ToArray();
        }

        #endregion

        #region Private Methods

        private static FixtureMetrics Measure(ReadOnlySpan<byte> xml)
        {
            using var names = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var attributes = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var text = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var elementCount = 0;
            var attributeCount = 0;
            var commentCount = 0;
            var processingInstructionCount = 0;
            var textBytes = 0L;
            var reader = new Utf8XmlReader(xml, ReaderOptions);
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case XmlTokenType.StartElement:
                        elementCount++;
                        AppendName(names, ref reader);
                        names.AppendData("\n"u8);
                        while (reader.MoveToNextAttribute())
                        {
                            attributeCount++;
                            AppendName(attributes, ref reader);
                            attributes.AppendData("="u8);
                            attributes.AppendData(reader.ValueSpan);
                            attributes.AppendData("\n"u8);
                        }

                        reader.MoveToElement();
                        break;
                    case XmlTokenType.Text:
                    case XmlTokenType.CData:
                        textBytes += reader.ValueSpan.Length;
                        text.AppendData(reader.ValueSpan);
                        break;
                    case XmlTokenType.Comment:
                        commentCount++;
                        break;
                    case XmlTokenType.ProcessingInstruction:
                        processingInstructionCount++;
                        break;
                }
            }

            return new FixtureMetrics(
                elementCount,
                attributeCount,
                commentCount,
                processingInstructionCount,
                textBytes,
                Convert.ToHexString(names.GetHashAndReset()),
                Convert.ToHexString(attributes.GetHashAndReset()),
                Convert.ToHexString(text.GetHashAndReset()));
        }

        private static void AppendName(IncrementalHash hash, ref Utf8XmlReader reader)
        {
            hash.AppendData("{"u8);
            hash.AppendData(reader.NamespaceUriSpan);
            hash.AppendData("}"u8);
            hash.AppendData(reader.LocalNameSpan);
        }

        #endregion

    }

}
