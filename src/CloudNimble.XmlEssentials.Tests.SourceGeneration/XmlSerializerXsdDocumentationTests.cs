using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The documentation comment the XSD generator writes on a class from the <c>xs:documentation</c> of its
    /// declaration: what text it holds, how its whitespace is kept, and that it is well-formed XML that compiles.
    /// </summary>
    [TestClass]
    public class XmlSerializerXsdDocumentationTests
    {

        #region Public Methods

        [TestMethod]
        public void DocumentationOnSeveralIndentedLines_IsOneLine_WhenItsWhitespaceIsNotPreserved()
        {
            // Without xml:space="preserve" the ends of the text are trimmed and each line break is a space.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Order">
                    <xs:annotation>
                      <xs:documentation>

                        A purchase order.
                        It has lines.

                      </xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Order").Should().Equal("    /// <summary>", "    /// A purchase order.         It has lines.", "    /// </summary>");
            Xml(run.Compilation, "Order").Should().Be("<member name=\"T:XmlEssentials.Generated.Order\">\n    <summary>\n    A purchase order.         It has lines.\n    </summary>\n</member>\n");
        }

        [TestMethod]
        public void DocumentationUnderXmlSpacePreserve_KeepsItsLinesAndIndentation()
        {
            // xml:space="preserve" asks for the whitespace to be kept (XML 1.0, 2.10), so each line of the text is a
            // line of the comment, with its indentation, and the blank lines and the ends are kept too.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:annotation>
                      <xs:documentation xml:space="preserve">
                  A note has:
                    - a title,
                    - a body.

                  Nothing else.
                      </xs:documentation>
                    </xs:annotation>
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Text" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Note").Should().Equal(
                "    /// <summary>",
                "    /// ",
                "    ///   A note has:",
                "    ///     - a title,",
                "    ///     - a body.",
                "    /// ",
                "    ///   Nothing else.",
                "    ///       ",
                "    /// </summary>");
            Xml(run.Compilation, "Note").Should().Be("<member name=\"T:XmlEssentials.Generated.Note\">\n    <summary>\n    \n      A note has:\n        - a title,\n        - a body.\n    \n      Nothing else.\n          \n    </summary>\n</member>\n");
        }

        [TestMethod]
        public void DocumentationWithCharactersThatEndALineOfCSharp_HoldsThemAsCharacterReferences()
        {
            // XML 1.0 allows U+0085, U+2028 and U+2029 in text and does not read them as line breaks, but C# ends a
            // line at each of them and at a carriage return, which a character reference puts in the text. Written
            // as they are, the rest of the text would be code. The comment holds each as a character reference,
            // so the class compiles and its documentation has the same characters.
            var nel = ((char)0x85).ToString();
            var ls = ((char)0x2028).ToString();
            var ps = ((char)0x2029).ToString();
            var schema = "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">\n"
                + "  <xs:element name=\"Joined\"><xs:annotation><xs:documentation>a" + nel + "b" + ls + "c" + ps + "d&#xD;e</xs:documentation></xs:annotation><xs:complexType/></xs:element>\n"
                + "  <xs:element name=\"Kept\"><xs:annotation><xs:documentation xml:space=\"preserve\">a" + nel + "b" + ls + "c" + ps + "d&#xD;e</xs:documentation></xs:annotation><xs:complexType/></xs:element>\n"
                + "</xs:schema>";

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Joined").Should().Equal("    /// <summary>", "    /// a&#x85;b&#x2028;c&#x2029;d e", "    /// </summary>");
            Comment(run.Generated, "Kept").Should().Equal("    /// <summary>", "    /// a&#x85;b&#x2028;c&#x2029;d&#xD;e", "    /// </summary>");
            Xml(run.Compilation, "Joined").Should().Be("<member name=\"T:XmlEssentials.Generated.Joined\">\n    <summary>\n    a&#x85;b&#x2028;c&#x2029;d e\n    </summary>\n</member>\n");
        }

        [TestMethod]
        public void DocumentationWithElementsInside_KeepsTheirText_AndTheWhitespaceBetweenThem()
        {
            // The content of xs:documentation is any XML (XML Schema Part 1, 3.13.2). Its text is that of every
            // element inside it, in document order, so the words of markup are kept and those of two paragraphs
            // stay apart. Documentation that is only an XHTML paragraph documents the class.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:h="http://www.w3.org/1999/xhtml">
                  <xs:element name="Bold">
                    <xs:annotation>
                      <xs:documentation>Use <b>bold</b> text<i/> here.</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                  <xs:element name="Paragraphs">
                    <xs:annotation>
                      <xs:documentation><h:p>One.</h:p> <h:p>Two.</h:p></xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                  <xs:element name="Xhtml">
                    <xs:annotation>
                      <xs:documentation><h:p>Only a paragraph.</h:p></xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Bold").Should().Equal("    /// <summary>", "    /// Use bold text here.", "    /// </summary>");
            Comment(run.Generated, "Paragraphs").Should().Equal("    /// <summary>", "    /// One. Two.", "    /// </summary>");
            Comment(run.Generated, "Xhtml").Should().Equal("    /// <summary>", "    /// Only a paragraph.", "    /// </summary>");
        }

        [TestMethod]
        public void DocumentationWithMarkupCharactersAndCData_IsEscapedText()
        {
            // A character that is markup in XML is written escaped, whether the schema escaped it or held it in a
            // CDATA section, so the comment is well-formed and says what the schema says.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Escaped">
                    <xs:annotation>
                      <xs:documentation>a &lt; b &amp;&amp; c &gt; d, ]]&gt; and */ and &lt;see cref="X"/&gt;</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                  <xs:element name="CData">
                    <xs:annotation>
                      <xs:documentation><![CDATA[x < y & z]]> and <![CDATA[<tag/>]]></xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Escaped").Should().Equal("    /// <summary>", "    /// a &lt; b &amp;&amp; c &gt; d, ]]&gt; and */ and &lt;see cref=\"X\"/&gt;", "    /// </summary>");
            Comment(run.Generated, "CData").Should().Equal("    /// <summary>", "    /// x &lt; y &amp; z and &lt;tag/&gt;", "    /// </summary>");
            Xml(run.Compilation, "CData").Should().Be("<member name=\"T:XmlEssentials.Generated.CData\">\n    <summary>\n    x &lt; y &amp; z and &lt;tag/&gt;\n    </summary>\n</member>\n");
        }

        [TestMethod]
        public void SeveralDocumentationsInOneAnnotation_TheFirstWithWordsIsTheSummary_WhateverItsLanguage()
        {
            // A comment has no language of its own, so the generator does not choose among the xml:lang of the
            // documentation: the first that has words is the summary, and the others are not copied.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:annotation>
                      <xs:documentation xml:lang="de"> </xs:documentation>
                      <xs:documentation xml:lang="de">Eine Notiz.</xs:documentation>
                      <xs:documentation xml:lang="en">A note.</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Note").Should().Equal("    /// <summary>", "    /// Eine Notiz.", "    /// </summary>");
        }

        [TestMethod]
        public void XmlSpaceOnAnElementAroundTheDocumentation_AppliesToIt_UntilANearerOneSaysOtherwise()
        {
            // xml:space applies to everything inside the element it is on, and a nearer xml:space overrides it. The
            // reader takes the value without the whitespace around it, and so does the generator.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xml:space="preserve">
                  <xs:element name="Kept">
                    <xs:annotation>
                      <xs:documentation>Two
                  lines.</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                  <xs:element name="Joined">
                    <xs:annotation xml:space="default">
                      <xs:documentation>Two
                  lines.</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                  <xs:element name="KeptAgain">
                    <xs:annotation xml:space="default">
                      <xs:documentation xml:space=" preserve ">Two
                  lines.</xs:documentation>
                    </xs:annotation>
                    <xs:complexType/>
                  </xs:element>
                </xs:schema>
                """;

            var run = Generate(schema);

            run.Problems.Should().BeEmpty();
            Comment(run.Generated, "Kept").Should().Equal("    /// <summary>", "    /// Two", "    ///   lines.", "    /// </summary>");
            Comment(run.Generated, "Joined").Should().Equal("    /// <summary>", "    /// Two   lines.", "    /// </summary>");
            Comment(run.Generated, "KeptAgain").Should().Equal("    /// <summary>", "    /// Two", "    ///   lines.", "    /// </summary>");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the documentation comment lines of the generated file of a class.
        /// </summary>
        /// <param name="generated">The generated trees.</param>
        /// <param name="className">The class.</param>
        /// <returns>The lines that start with <c>///</c>, without their line ends, on every OS.</returns>
        private static List<string> Comment(IEnumerable<SyntaxTree> generated, string className)
        {
            return [.. generated.Single(tree => Path.GetFileName(tree.FilePath) == "XmlEssentials.Generated." + className + ".g.cs").ToString()
                .Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.TrimStart().StartsWith("///", System.StringComparison.Ordinal))];
        }

        /// <summary>
        /// Runs the generators on <paramref name="schema"/>, with documentation comments checked.
        /// </summary>
        /// <param name="schema">The text of <c>notes.xsd</c>.</param>
        /// <returns>
        /// The compilation with the generated code, the generated trees, and each warning and error of the run but
        /// CS1591, with which a public generated member that has no comment is reported.
        /// </returns>
        private static (Compilation Compilation, IEnumerable<SyntaxTree> Generated, List<string> Problems) Generate(string schema)
        {
            var (compilation, diagnostics, generated) = GeneratorTestHost.RunWithDocumentationComments("public static class Marker { }", [new TestAdditionalText("notes.xsd", schema)]);
            return (compilation, generated, [.. diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning && d.Id != "CS1591").Select(d => d.ToString())]);
        }

        /// <summary>
        /// Returns the documentation the compiler reads from the comment of a class.
        /// </summary>
        /// <param name="compilation">The compilation with the generated code.</param>
        /// <param name="className">The class.</param>
        /// <returns>The XML of the documentation, with its line ends written as line feeds on every OS.</returns>
        private static string? Xml(Compilation compilation, string className)
        {
            return compilation.GetTypeByMetadataName("XmlEssentials.Generated." + className)!.GetDocumentationCommentXml()?.Replace("\r\n", "\n");
        }

        #endregion

    }

}
