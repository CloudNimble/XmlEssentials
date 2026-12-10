using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using CloudNimble.Breakdance.Assemblies;
using CloudNimble.XmlEssentials.Tests.POCOs.Podcast;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Writes the baselines that the real-document tests compare this library against, using the BCL's
    /// <c>System.Xml</c> as the independent reader.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>BCL XML is used here with the repository owner's explicit permission, as a one-time override of
    /// the rule that unit tests do not use <c>System.Xml</c>.</strong> The permission covers exactly two uses:
    /// <see cref="WriteFixtureMetrics(string)"/> reads the fixture documents with <c>System.Xml.XmlReader</c>,
    /// and <see cref="WritePodcastFeedValues(string)"/> reads the podcast feed with <c>System.Xml.Linq</c>.
    /// Both run only when baselines are generated (<c>dotnet breakdance generate</c>), never when tests run, and
    /// their output is a committed file reviewed in the pull request that changes it. No test calls them, and no
    /// test parses or builds an expected value with BCL XML. This permission does not extend to any other use
    /// of BCL XML in the tests, and must not be read as allowing one.
    /// </para>
    /// <para>
    /// The documents are the committed files under <c>Fixtures</c>, as they were retrieved. Generation reads them
    /// from disk; it never fetches the podcast feed from the network.
    /// </para>
    /// </remarks>
    internal static class FixtureBaselines
    {

        #region Fields

        /// <summary>
        /// The name of the baseline that <see cref="WriteFixtureMetrics(string)"/> writes under <c>Baselines</c>.
        /// </summary>
        internal const string FixtureMetricsFile = "FixtureMetrics.txt";

        /// <summary>
        /// The name of the baseline that <see cref="WritePodcastFeedValues(string)"/> writes under <c>Baselines</c>.
        /// </summary>
        internal const string PodcastFeedValuesFile = "PodcastFeedValues.txt";

        /// <summary>
        /// The fixture documents inside the supported subset, by their path under <c>Fixtures</c>.
        /// </summary>
        /// <remarks>
        /// Add a document here, and its entry to <c>Fixtures/README.md</c>, then regenerate the baselines.
        /// </remarks>
        private static readonly string[] MeasuredDocuments =
        [
            "captivate/whatsyourstorypod.rss",
            "pugixml/large.xml",
            "quick-xml/document.xml",
            "quick-xml/libreoffice_document.fodt",
            "quick-xml/linescore.xml",
            "quick-xml/players.xml",
            "quick-xml/rpm_filelists.xml",
            "quick-xml/rpm_other.xml",
            "quick-xml/rpm_primary.xml",
            "quick-xml/rpm_primary2.xml",
            "quick-xml/sample_1.xml",
            "quick-xml/sample_config.xml",
            "quick-xml/sample_ns.xml",
            "quick-xml/sample_rss.xml",
            "quick-xml/test_writer_indent.xml",
        ];

        private const string PodcastFeed = "captivate/whatsyourstorypod.rss";

        #endregion

        #region Public Methods

        /// <summary>
        /// Writes <c>Baselines/FixtureMetrics.txt</c>: for each document in <see cref="MeasuredDocuments"/>, its
        /// element, attribute, comment and processing instruction counts, the UTF-8 length of its character data,
        /// and SHA-256 digests of its names, attributes and character data, as <c>System.Xml.XmlReader</c> reports
        /// them.
        /// </summary>
        /// <param name="projectPath">The test project's folder, supplied by Breakdance.</param>
        /// <remarks>
        /// One tab-separated line a document, after a header line. A name is hashed as <c>{namespace}local</c> and a
        /// line feed; an attribute, namespace declarations included, as <c>{namespace}local=value</c> and a line
        /// feed, with the normalized value; character data (text, CDATA and whitespace inside the document element)
        /// is hashed as it is, in document order. Whitespace before or after the document element is markup, not
        /// character data, and is left out. Uses BCL XML under the permission described on <see cref="FixtureBaselines"/>.
        /// </remarks>
        [BreakdanceBaseline]
        public static void WriteFixtureMetrics(string projectPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

            var lines = new List<string> { "file\telements\tattributes\tcomments\tprocessingInstructions\ttextBytes\tnameDigest\tattributeDigest\ttextDigest" };
            foreach (var document in MeasuredDocuments)
            {
                lines.Add(document + "\t" + Measure(Path.Combine(projectPath, "Fixtures", document.Replace('/', Path.DirectorySeparatorChar))));
            }

            Write(projectPath, FixtureMetricsFile, lines);
        }

        /// <summary>
        /// Writes <c>Baselines/PodcastFeedValues.txt</c>: one line for each attribute and each element with text in
        /// the podcast feed, as <c>System.Xml.Linq</c> reads them.
        /// </summary>
        /// <param name="projectPath">The test project's folder, supplied by Breakdance.</param>
        /// <remarks>
        /// A line is <c>path=value</c>, and the lines are sorted by ordinal. A path names each element with the
        /// prefix the feed uses and its position among the siblings of the same name, such as
        /// <c>/rss[1]/channel[1]/item[3]/title[1]</c>, and an attribute as <c>/@name</c> after its element.
        /// Namespace declarations are left out. A backslash in a value is written as two, and a line feed as a
        /// backslash and <c>n</c>. Uses BCL XML under the permission described on <see cref="FixtureBaselines"/>.
        /// </remarks>
        [BreakdanceBaseline]
        public static void WritePodcastFeedValues(string projectPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

            var feed = XDocument.Load(Path.Combine(projectPath, "Fixtures", PodcastFeed.Replace('/', Path.DirectorySeparatorChar)));
            var lines = new List<string>();
            AddValues(lines, feed.Root!, "/" + NameOf(feed.Root!) + "[1]");
            lines.Sort(StringComparer.Ordinal);

            Write(projectPath, PodcastFeedValuesFile, lines);
        }

        #endregion

        #region Private Methods

        private static void AddValues(List<string> lines, XElement element, string path)
        {
            foreach (var attribute in element.Attributes().Where(static a => !a.IsNamespaceDeclaration))
            {
                lines.Add(path + "/@" + attribute.Name.LocalName + "=" + Escape(attribute.Value));
            }

            var children = element.Elements().ToList();
            if (children.Count == 0)
            {
                if (element.Value.Length > 0)
                {
                    lines.Add(path + "=" + Escape(element.Value));
                }

                return;
            }

            var positions = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var child in children)
            {
                var name = NameOf(child);
                positions[name] = positions.GetValueOrDefault(name) + 1;
                AddValues(lines, child, path + "/" + name + "[" + positions[name].ToString(CultureInfo.InvariantCulture) + "]");
            }
        }

        private static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\n", "\\n");
        }

        private static string Measure(string path)
        {
            using var names = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var attributes = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var text = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var elements = 0;
            var attributeCount = 0;
            var comments = 0;
            var processingInstructions = 0;
            var textBytes = 0L;
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, IgnoreComments = false, IgnoreWhitespace = false });
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        elements++;
                        names.AppendData(Encoding.UTF8.GetBytes("{" + reader.NamespaceURI + "}" + reader.LocalName + "\n"));
                        while (reader.MoveToNextAttribute())
                        {
                            attributeCount++;
                            attributes.AppendData(Encoding.UTF8.GetBytes("{" + reader.NamespaceURI + "}" + reader.LocalName + "=" + reader.Value + "\n"));
                        }

                        reader.MoveToElement();
                        break;
                    case XmlNodeType.Text:
                    case XmlNodeType.CDATA:
                    case XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace when reader.Depth > 0:
                        var value = Encoding.UTF8.GetBytes(reader.Value);
                        textBytes += value.Length;
                        text.AppendData(value);
                        break;
                    case XmlNodeType.Comment:
                        comments++;
                        break;
                    case XmlNodeType.ProcessingInstruction:
                        processingInstructions++;
                        break;
                }
            }

            return string.Join(
                '\t',
                elements.ToString(CultureInfo.InvariantCulture),
                attributeCount.ToString(CultureInfo.InvariantCulture),
                comments.ToString(CultureInfo.InvariantCulture),
                processingInstructions.ToString(CultureInfo.InvariantCulture),
                textBytes.ToString(CultureInfo.InvariantCulture),
                Convert.ToHexString(names.GetHashAndReset()),
                Convert.ToHexString(attributes.GetHashAndReset()),
                Convert.ToHexString(text.GetHashAndReset()));
        }

        private static string NameOf(XElement element)
        {
            var prefix = element.Name.NamespaceName switch
            {
                "" => string.Empty,
                PodcastNamespaces.Atom => "atom:",
                PodcastNamespaces.Content => "content:",
                PodcastNamespaces.Itunes => "itunes:",
                PodcastNamespaces.Podcast => "podcast:",
                var other => throw new InvalidOperationException("The feed has no element in namespace '" + other + "'."),
            };

            return prefix + element.Name.LocalName;
        }

        private static void Write(string projectPath, string fileName, List<string> lines)
        {
            var directory = Path.Combine(projectPath, "Baselines");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, fileName), string.Join('\n', lines) + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        #endregion

    }

}
