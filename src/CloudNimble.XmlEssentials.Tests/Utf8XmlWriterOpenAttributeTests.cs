using System;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Writes that belong on a start tag or in content, called while an attribute value is open on
    /// <see cref="Utf8XmlWriter"/>.
    /// </summary>
    /// <remarks>
    /// Each call must throw before it writes anything, so the caller can still end the attribute and the element and
    /// get a well-formed document. Every test asserts the exact message and then the whole document written after it.
    /// </remarks>
    [TestClass]
    public class Utf8XmlWriterOpenAttributeTests
    {

        #region Fields

        private const string OpenTagMessage = "Attributes must be written on an open start tag.";

        private static readonly string Xsi = XmlNamespaces.Xsi;

        #endregion

        #region Public Methods

        [TestMethod]
        public void NilValue_InAnAttribute_WhenXsiIsDeclaredOnTheElement_ThrowsAndWritesNothing()
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteNamespaceDeclaration("xsi", Xsi);
                w.WriteStartAttribute("b");
                message = MessageOf(w.WriteNilValue);
                w.WriteEndAttribute();
                w.WriteEndElement();
            });

            message.Should().Be(OpenTagMessage);
            xml.Should().Be("<a xmlns:xsi=\"" + Xsi + "\" b=\"\"/>");
        }

        [TestMethod]
        public void NilValue_InAnAttribute_WhenXsiIsDeclaredOnAnAncestor_ThrowsAndWritesNothing()
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("r");
                w.WriteNamespaceDeclaration("xsi", Xsi);
                w.WriteStartElement("a");
                w.WriteStartAttribute("b");
                message = MessageOf(w.WriteNilValue);
                w.WriteEndAttribute();
                w.WriteEndElement();
                w.WriteEndElement();
            });

            message.Should().Be(OpenTagMessage);
            xml.Should().Be("<r xmlns:xsi=\"" + Xsi + "\"><a b=\"\"/></r>");
        }

        [TestMethod]
        public void NilValue_InTheMiddleOfAnAttributeValue_ThrowsAndWritesNothing()
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteNamespaceDeclaration("xsi", Xsi);
                w.WriteStartAttribute("b");
                w.WriteStringValue("x");
                message = MessageOf(w.WriteNilValue);
                w.WriteStringValue("y");
                w.WriteEndAttribute();
                w.WriteEndElement();
            });

            message.Should().Be(OpenTagMessage);
            xml.Should().Be("<a xmlns:xsi=\"" + Xsi + "\" b=\"xy\"/>");
        }

        [TestMethod]
        public void NilValue_InAnAttribute_WhenXsiIsNotInScope_ThrowsWithoutDeclaringIt()
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteStartAttribute("b");
                message = MessageOf(w.WriteNilValue);
                w.WriteEndAttribute();
                w.WriteEndElement();
            });

            message.Should().Be(OpenTagMessage);
            xml.Should().Be("<a b=\"\"/>");
        }

        [TestMethod]
        public void NilValue_WithNoStartTagOpen_Throws()
        {
            XmlWriterHarness.ThrownMessage(w => w.WriteNilValue()).Should().Be(OpenTagMessage);
            XmlWriterHarness.ThrownMessage(w =>
            {
                w.WriteStartElement("a");
                w.WriteStringValue("x");
                w.WriteNilValue();
            }).Should().Be(OpenTagMessage);
        }

        [TestMethod]
        public void NilValue_AfterTheAttributeEnds_IsWritten()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteNamespaceDeclaration("xsi", Xsi);
                w.WriteStartAttribute("b");
                w.WriteStringValue("x");
                w.WriteEndAttribute();
                w.WriteNilValue();
                w.WriteEndElement();
            }).Should().Be("<a xmlns:xsi=\"" + Xsi + "\" b=\"x\" xsi:nil=\"true\"/>");
        }

        [TestMethod]
        public void CData_InAnAttribute_ThrowsAndWritesNothing()
        {
            Action<Utf8XmlWriter>[] calls =
            [
                w => w.WriteCData("x"),
                w => w.WriteCData("x".AsSpan()),
                w => w.WriteCData("x"u8),
            ];

            foreach (var call in calls)
            {
                InAttribute(call).Should().Be(("CDATA is not allowed in an attribute value.", "<a b=\"v\"/>"));
            }
        }

        [TestMethod]
        public void Comment_InAnAttribute_ThrowsAndWritesNothing()
        {
            Action<Utf8XmlWriter>[] calls =
            [
                w => w.WriteComment("x"),
                w => w.WriteComment("x".AsSpan()),
                w => w.WriteComment("x"u8),
            ];

            foreach (var call in calls)
            {
                InAttribute(call).Should().Be(("A comment is not allowed in an attribute value.", "<a b=\"v\"/>"));
            }
        }

        [TestMethod]
        public void ProcessingInstruction_InAnAttribute_ThrowsAndWritesNothing()
        {
            InAttribute(w => w.WriteProcessingInstruction("pi", "x"))
                .Should().Be(("A processing instruction is not allowed in an attribute value.", "<a b=\"v\"/>"));
            InAttribute(w => w.WriteProcessingInstruction("pi", null))
                .Should().Be(("A processing instruction is not allowed in an attribute value.", "<a b=\"v\"/>"));
        }

        [TestMethod]
        public void Markup_AfterTheAttributeEnds_IsWrittenAsContent()
        {
            XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteStartAttribute("b");
                w.WriteStringValue("v");
                w.WriteEndAttribute();
                w.WriteComment("c");
                w.WriteProcessingInstruction("pi", "d");
                w.WriteCData("e");
                w.WriteEndElement();
            }).Should().Be("<a b=\"v\"><!--c--><?pi d?><![CDATA[e]]></a>");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Opens <c>&lt;a b="v</c>, runs <paramref name="call"/>, then ends the attribute and the element.
        /// </summary>
        /// <param name="call">The write to make while the attribute value is open.</param>
        /// <returns>The message <paramref name="call"/> threw, or null, and the document written.</returns>
        private static (string? Message, string Xml) InAttribute(Action<Utf8XmlWriter> call)
        {
            string? message = null;
            var xml = XmlWriterHarness.ToXml(w =>
            {
                w.WriteStartElement("a");
                w.WriteStartAttribute("b");
                w.WriteStringValue("v");
                message = MessageOf(() => call(w));
                w.WriteEndAttribute();
                w.WriteEndElement();
            });

            return (message, xml);
        }

        /// <summary>
        /// Runs <paramref name="call"/> and returns the message of the <see cref="XmlException"/> it throws.
        /// </summary>
        /// <param name="call">The write to make.</param>
        /// <returns>The message, or null when <paramref name="call"/> did not throw.</returns>
        private static string? MessageOf(Action call)
        {
            try
            {
                call();
            }
            catch (XmlException ex)
            {
                return ex.Message;
            }

            return null;
        }

        #endregion

    }

}
