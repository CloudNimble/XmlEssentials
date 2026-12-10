using System;
using System.IO;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Namespace declarations on <see cref="Utf8XmlWriter"/>, however they are written: with the declaration methods, with
    /// the attribute methods, or by the writer for a name in a namespace.
    /// </summary>
    /// <remarks>
    /// Every way leads to one record of the start tag's declarations, so a declaration is checked once, is in scope for
    /// the names written after it, and cannot change the namespace of a name the tag has already written.
    /// </remarks>
    [TestClass]
    public class Utf8XmlWriterNamespaceDeclarationTests
    {

        #region Fields

        private const string DefaultInUse = "A namespace declaration cannot change the default namespace that this start tag already uses.";

        private const string Duplicate = "Duplicate attribute.";

        private const string PrefixInUse = "A namespace declaration cannot rebind a prefix that this start tag already uses.";

        private const string X = "http://www.w3.org/2000/xmlns/";

        #endregion

        #region Public Methods

        [TestMethod]
        public void DefaultDeclaration_ThroughBothApis_IsADuplicate()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteDefaultNamespace("urn:a");
                w.WriteAttributeString("xmlns", "urn:b");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "urn:b");
                w.WriteDefaultNamespace("urn:a");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "urn:a");
                w.WriteAttributeString("xmlns", "urn:b");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "urn:a");
                w.WriteAttributeString("xmlns", "urn:b");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteDefaultNamespace("urn:a");
                w.WriteAttributeString("xmlns", "urn:a");
            }).Should().Be(Duplicate);
        }

        [TestMethod]
        public void DefaultDeclaration_StartedAsAnAttribute_IsReportedAsADuplicateAtTheStart()
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteDefaultNamespace("urn:a");
                try
                {
                    w.WriteStartAttribute("xmlns");
                }
                catch (XmlException ex)
                {
                    message = ex.Message;
                }

                w.WriteEndElement();
            });

            message.Should().Be(Duplicate);
            xml.Should().Be("<r xmlns=\"urn:a\"/>");
        }

        [TestMethod]
        public void PrefixDeclaration_ThroughBothApis_IsADuplicate()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteNamespaceDeclaration("p", "urn:a");
                w.WriteAttributeString("xmlns", "p", null, "urn:b");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "p", null, "urn:b");
                w.WriteNamespaceDeclaration("p", "urn:a");
            }).Should().Be(Duplicate);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteAttributeString("p", X, "urn:b");
            }).Should().Be(Duplicate);
        }

        [TestMethod]
        public void DefaultDeclaration_AsAnAttribute_IsInScopeForWhatFollows()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "urn:b");
                w.WriteStartElement("c", "");
                w.WriteEndElement();
                w.WriteStartElement("d", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"urn:b\"><c xmlns=\"\"/><d/></r>");
        }

        [TestMethod]
        public void PrefixDeclaration_AsAnAttribute_IsInScopeForWhatFollows()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "p", null, "urn:b");
                w.WriteAttributeString("p", "x", "urn:b", "1");
                w.WriteStartElement("p", "c", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns:p=\"urn:b\" p:x=\"1\"><p:c/></r>");
        }

        [TestMethod]
        public void Declaration_ThroughEveryAttributeOverload_IsWritten()
        {
            const string expected = "<r xmlns=\"urn:b\"><c/></r>";
            Action<Utf8XmlWriter>[] declarations =
            [
                w => w.WriteAttributeString("xmlns", "urn:b"),
                w => w.WriteAttributeString("xmlns".AsSpan(), "urn:b".AsSpan()),
                w => w.WriteAttributeString("xmlns"u8, "urn:b"u8),
                w => w.WriteAttributeString("xmlns", null, "urn:b"),
                w => w.WriteAttributeString("xmlns", X, "urn:b"),
                w => w.WriteAttributeString(null, "xmlns", X, "urn:b"),
                w =>
                {
                    w.WriteStartAttribute("xmlns".AsSpan());
                    w.WriteStringValue("urn:b");
                    w.WriteEndAttribute();
                },
            ];

            foreach (var declare in declarations)
            {
                XmlWriterHarness.ToXml(w =>
                {
                    w.WriteStartElement("r");
                    declare(w);
                    w.WriteStartElement("c", "urn:b");
                    w.WriteEndElement();
                    w.WriteEndElement();
                }).Should().Be(expected);
            }
        }

        [TestMethod]
        public void Declaration_AsANumberAttribute_IsWritten()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeNumber("xmlns", 5);
                w.WriteStartElement("c", "5");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"5\"><c/></r>");
        }

        [TestMethod]
        public void Declaration_WrittenInParts_PutsTheWholeValueInScope()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteStartAttribute("xmlns", "p", null);
                w.WriteStringValue("urn:");
                w.WriteStringValueSegment("a&".AsSpan(), isFinalSegment: false);
                w.WriteStringValueSegment("b".AsSpan(), isFinalSegment: true);
                w.WriteEndAttribute();
                w.WriteStartElement("p", "c", "urn:a&b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns:p=\"urn:a&amp;b\"><p:c/></r>");
        }

        [TestMethod]
        public void Declaration_WithCharactersThatAreEscaped_IsInScopeAsWritten()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "urn:\"a\"\t<b>");
                w.WriteStartElement("c", "urn:\"a\"\t<b>");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"urn:&quot;a&quot;&#x9;&lt;b>\"><c/></r>");
        }

        [TestMethod]
        public void Declaration_WithARawValue_IsInScopeAsAReaderReadsIt()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteStartAttribute("xmlns");
                w.WriteRawValue("urn:a&#x26;b");
                w.WriteEndAttribute();
                w.WriteStartElement("c", "urn:a&b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"urn:a&#x26;b\"><c/></r>");
        }

        [TestMethod]
        public void Declaration_WithAnUncheckedRawValueThatIsNotWellFormed_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteStartAttribute("xmlns");
                w.WriteRawValue("urn:a&b", skipInputValidation: true);
                w.WriteEndAttribute();
            }).Should().Be("The namespace declaration is not well formed: Unexpected end of XML.");
        }

        [TestMethod]
        public void Declaration_WithEscapedCharacters_IsReadAsXml11ReadsIt()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "urn:a\u0085&b");
                w.WriteStartElement("c", "urn:a\u0085&b");
                w.WriteEndElement();
                w.WriteEndElement();
            }, new XmlWriterOptions { OmitXmlDeclaration = true, Version = XmlVersion.Version11 })
                .Should().Be("<r xmlns=\"urn:a&#x85;&amp;b\"><c/></r>");
        }

        [TestMethod]
        public void Declaration_FlushedWhileItsValueIsOpen_WritesOnlyWhatIsBeforeIt()
        {
            using var stream = new MemoryStream();
            var writer = new Utf8XmlWriter(stream, new XmlWriterOptions { OmitXmlDeclaration = true });
            writer.WriteStartElement("r");
            writer.WriteStartAttribute("xmlns");
            writer.WriteStringValue("urn:");
            writer.BytesPending.Should().Be(2);
            writer.Flush();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("<r");
            writer.BytesCommitted.Should().Be(2);
            writer.BytesPending.Should().Be(0);
            writer.WriteStringValue("b");
            writer.WriteEndAttribute();
            writer.WriteEndElement();
            writer.Dispose();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("<r xmlns=\"urn:b\"/>");
        }

        [TestMethod]
        public void Declaration_FlushedAsynchronouslyWhileItsValueIsOpen_WritesOnlyWhatIsBeforeIt()
        {
            using var stream = new MemoryStream();
            var writer = new Utf8XmlWriter(stream, new XmlWriterOptions { OmitXmlDeclaration = true });
            writer.WriteStartElement("r");
            writer.WriteStartAttribute("xmlns");
            writer.WriteStringValue("urn:");
            writer.FlushAsync().GetAwaiter().GetResult();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("<r");
            writer.WriteStringValue("b");
            writer.WriteEndAttribute();
            writer.WriteEndElement();
            writer.Dispose();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("<r xmlns=\"urn:b\"/>");
        }

        [TestMethod]
        public void Declaration_LeftOpenByReset_IsDropped()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteStartAttribute("xmlns");
                w.WriteStringValue("urn:a");
                w.Reset();
                w.WriteStartElement("s");
                w.WriteEndElement();
            }).Should().Be("<s/>");
        }

        [TestMethod]
        public void Declaration_LeftOpenByDispose_IsDropped()
        {
            using var stream = new MemoryStream();
            var writer = new Utf8XmlWriter(stream, new XmlWriterOptions { OmitXmlDeclaration = true, SkipValidation = true });
            writer.WriteStartElement("r");
            writer.WriteStartAttribute("xmlns");
            writer.WriteStringValue("urn:a");
            writer.Dispose();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("<r");
        }

        [TestMethod]
        public void ElementInTheXmlnsNamespace_Throws()
        {
            const string message = "Element names must not be in the xmlns namespace.";
            XmlWriterHarness.ThrownMessage(w => w.WriteStartElement("e", X)).Should().Be(message);
            XmlWriterHarness.ThrownMessage(w => w.WriteStartElement("e".AsSpan(), X.AsSpan())).Should().Be(message);
            XmlWriterHarness.ThrownMessage(w => w.WriteEmptyElement("e", X)).Should().Be(message);
            XmlWriterHarness.ThrownMessage(w => w.WriteElementString("e", X, "v")).Should().Be(message);
            XmlWriterHarness.ThrownMessage(w => w.WriteStartElement("p", "e", X)).Should().Be(message);
            XmlWriterHarness.ThrownMessage(w => new XmlElementNode("e", X).WriteTo(w)).Should().Be(message);
        }

        [TestMethod]
        public void ElementInTheXmlnsNamespace_IsWrittenAsAskedWhenValidationIsSkipped()
        {
            XmlWriterHarness.ToXml(w => w.WriteEmptyElement("e", X), new XmlWriterOptions { OmitXmlDeclaration = true, SkipValidation = true })
                .Should().Be("<xmlns:e/>");
        }

        [TestMethod]
        public void AttributeInTheXmlnsNamespace_IsCheckedAsTheDeclarationItIs()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("a", X, X);
            }).Should().Be("The xml and xmlns namespaces cannot be bound to another prefix.");
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xml", X, "urn:b");
            }).Should().Be("The xml prefix cannot be rebound.");
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("a", X, "");
            }).Should().Be("Prefix undeclaration is not allowed in XML 1.0.");
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "xmlns", null, "urn:b");
            }).Should().Be("The xmlns prefix cannot be declared.");
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", X, X);
            }).Should().Be("The xml and xmlns namespaces cannot be declared as the default namespace.");
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("q", "a", X, "urn:b");
            }).Should().Be("The xml and xmlns namespaces cannot be bound to another prefix.");
        }

        [TestMethod]
        public void AttributeDeclaringTheXmlnsPrefix_IsWrittenWhenValidationIsSkipped()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xmlns", "xmlns", null, "urn:b");
                w.WriteEndElement();
            }, new XmlWriterOptions { OmitXmlDeclaration = true, SkipValidation = true })
                .Should().Be("<r xmlns:xmlns=\"urn:b\"/>");
        }

        [TestMethod]
        public void AttributeInTheXmlnsNamespace_IsWrittenAsADeclaration()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("a", X, "urn:b");
                w.WriteStartElement("a", "c", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns:a=\"urn:b\"><a:c/></r>");
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteAttributeString("xml", X, "http://www.w3.org/XML/1998/namespace");
                w.WriteEndElement();
            }).Should().Be("<r xmlns:xml=\"http://www.w3.org/XML/1998/namespace\"/>");
        }

        [TestMethod]
        public void AttributeInTheXmlnsNamespace_UndeclaresAPrefixInXml11()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteNamespaceDeclaration("a", "urn:a");
                w.WriteStartElement("c");
                w.WriteAttributeString("a", X, "");
                w.WriteEndElement();
                w.WriteEndElement();
            }, new XmlWriterOptions { OmitXmlDeclaration = true, Version = XmlVersion.Version11 })
                .Should().Be("<r xmlns:a=\"urn:a\"><c xmlns:a=\"\"/></r>");
        }

        [TestMethod]
        public void NodeAttributeInTheXmlnsNamespace_IsCheckedWhenWritten()
        {
            var r = new XmlElementNode("r");
            r.SetAttribute("a", X, X);
            FluentActions.Invoking(r.ToString).Should().ThrowExactly<XmlException>()
                .Which.Message.Should().Be("The xml and xmlns namespaces cannot be bound to another prefix.");

            var d = (XmlElementNode)XmlNode.Parse("<d xmlns='urn:b'/>")!;
            d.Attributes[0].LocalName = "xml";
            FluentActions.Invoking(d.ToString).Should().ThrowExactly<XmlException>()
                .Which.Message.Should().Be("The xml prefix cannot be rebound.");
        }

        [TestMethod]
        public void PrefixDeclaration_AfterTheElementUsedTheInheritedBinding_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteNamespaceDeclaration("p", "urn:b");
            }).Should().Be(PrefixInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("p", "c", "urn:a");
                w.WriteNamespaceDeclaration("p", "urn:b");
            }).Should().Be(PrefixInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteAttributeString("xmlns", "p", null, "urn:b");
            }).Should().Be(PrefixInUse);
        }

        [TestMethod]
        public void PrefixUndeclaration_AfterTheElementUsedTheInheritedBinding_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteNamespaceDeclaration("p", "");
            }, new XmlWriterOptions { OmitXmlDeclaration = true, Version = XmlVersion.Version11 }).Should().Be(PrefixInUse);
        }

        [TestMethod]
        public void PrefixDeclaration_AfterAnAttributeUsedTheInheritedBinding_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c");
                w.WriteAttributeString("p", "k", "urn:a", "v");
                w.WriteNamespaceDeclaration("p", "urn:b");
            }).Should().Be(PrefixInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r");
                w.WriteNamespaceDeclaration("xsi", XmlNamespaces.Xsi);
                w.WriteStartElement("c");
                w.WriteNilValue();
                w.WriteNamespaceDeclaration("xsi", "urn:other");
            }).Should().Be(PrefixInUse);
        }

        [TestMethod]
        public void DefaultDeclaration_AfterTheElementUsedTheInheritedDefault_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteDefaultNamespace("urn:b");
            }).Should().Be(DefaultInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteAttributeString("xmlns", "urn:b");
            }).Should().Be(DefaultInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "urn:a");
                w.WriteStartElement("c", "");
                w.WriteEndElement();
                w.WriteStartElement("d");
                w.WriteDefaultNamespace("");
                w.WriteStartElement("e", "");
                w.WriteDefaultNamespace("urn:b");
            }).Should().Be(DefaultInUse);
        }

        [TestMethod]
        public void DefaultDeclaration_OnAnElementAskedToBeInNoNamespace_Throws()
        {
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "");
                w.WriteDefaultNamespace("urn:b");
            }).Should().Be(DefaultInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r", "");
                w.WriteAttributeString("xmlns", "urn:b");
            }).Should().Be(DefaultInUse);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("r".AsSpan(), "".AsSpan());
                w.WriteDefaultNamespace("urn:b");
            }).Should().Be(DefaultInUse);
        }

        [TestMethod]
        public void DefaultDeclaration_OnAnElementWithNoNamespaceStated_IsTheElementsNamespace()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteDefaultNamespace("urn:b");
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"urn:b\"/>");
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r", "urn:a");
                w.WriteStartElement("c");
                w.WriteAttributeString("xmlns", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"urn:a\"><c xmlns=\"urn:b\"/></r>");
        }

        [TestMethod]
        public void Declaration_ThatKeepsTheNamespaceInUse_IsAllowed()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteNamespaceDeclaration("p", "urn:a");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<p:r xmlns:p=\"urn:a\"><p:c xmlns:p=\"urn:a\"/></p:r>");
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r", "");
                w.WriteDefaultNamespace("");
                w.WriteEndElement();
            }).Should().Be("<r xmlns=\"\"/>");
        }

        [TestMethod]
        public void Declaration_OfAPrefixTheTagHasNotUsed_IsAllowed()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("p", "c", "urn:a");
                w.WriteEndElement();
                w.WriteStartElement("d");
                w.WriteAttributeString("k", "v");
                w.WriteNamespaceDeclaration("p", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }).Should().Be("<p:r xmlns:p=\"urn:a\"><p:c/><d k=\"v\" xmlns:p=\"urn:b\"/></p:r>");
        }

        [TestMethod]
        public void Declaration_ThatRebindsAUsedPrefix_IsWrittenWhenValidationIsSkipped()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("p", "r", "urn:a");
                w.WriteStartElement("c", "urn:a");
                w.WriteNamespaceDeclaration("p", "urn:b");
                w.WriteEndElement();
                w.WriteEndElement();
            }, new XmlWriterOptions { OmitXmlDeclaration = true, SkipValidation = true })
                .Should().Be("<p:r xmlns:p=\"urn:a\"><p:c xmlns:p=\"urn:b\"/></p:r>");
        }

        [TestMethod]
        public void Document_ThatRedeclaresAnInheritedPrefix_IsWrittenAsParsed()
        {
            const string xml = "<p:r xmlns:p=\"urn:a\"><p:c xmlns:p=\"urn:b\" p:k=\"v\"/><c xmlns=\"\"/></p:r>";
            using var document = XmlDocument.Parse(xml);
            XmlWriterHarness.ToXml(w => document.WriteTo(w)).Should().Be(xml);

            var node = (XmlElementNode)XmlNode.Parse(xml)!;
            node.SetAttribute("n", "1");
            node.ToString().Should().Be("<p:r xmlns:p=\"urn:a\" n=\"1\"><p:c xmlns:p=\"urn:b\" p:k=\"v\"/><c xmlns=\"\"/></p:r>");
        }

        #endregion

    }

}
