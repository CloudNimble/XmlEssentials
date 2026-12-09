using System;
using System.Buffers;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Tests that the writer's record of what a binding was last found equal to (<see cref="XmlWriterNsBinding.Owner"/>)
    /// never stands in for a different namespace, and that attributes compared through their bindings find exactly the
    /// duplicates a comparison of URIs would.
    /// </summary>
    [TestClass]
    public class XmlWriterNamespaceIdentityTests
    {

        #region Fields

        private const string Rebound =
            "<p:r xmlns:p=\"urn:a\"><p:x/><x p:y=\"1\"/><p:e xmlns:p=\"urn:b\"><p:x/><x p:y=\"2\"/><p:t>v</p:t></p:e><p:x/><x p:y=\"3\"/><p:t>w</p:t></p:r>";

        #endregion

        #region Public Methods

        [TestMethod]
        public void Document_PrefixBoundAgainFurtherIn_WritesEveryNameInItsOwnNamespace()
        {
            using var document = XmlDocument.Parse(Rebound);

            Write(document.WriteTo).Should().Be(Rebound);
            Write(document.WriteTo).Should().Be(Rebound);
        }

        [TestMethod]
        public void Nodes_PrefixBoundAgainFurtherIn_WritesEveryNameInItsOwnNamespace()
        {
            var root = XmlNode.Parse(Rebound);
            Materialize(root);

            Write(root.WriteTo).Should().Be(Rebound);
        }

        [TestMethod]
        public void Nodes_OneNamespaceStringUnderAPrefixBoundToAnother_DeclaresItAgain()
        {
            var a = "urn:a";
            var root = new XmlElementNode("r", a, "p");
            root.Children.Add(new XmlElementNode("x", a, "p"));
            var inner = new XmlElementNode("e", "urn:b", "p");
            inner.Children.Add(new XmlElementNode("x", a, "p"));
            root.Children.Add(inner);
            root.Children.Add(new XmlElementNode("x", a, "p"));

            Write(root.WriteTo).Should().Be(
                "<p:r xmlns:p=\"urn:a\"><p:x/><p:e xmlns:p=\"urn:b\"><p:x xmlns:p=\"urn:a\"/></p:e><p:x/></p:r>");
        }

        [TestMethod]
        public void Nodes_AttributeWithOneNamespaceStringUnderAPrefixBoundToAnother_DeclaresItAgain()
        {
            var a = "urn:a";
            var root = new XmlElementNode("r", a, "p");
            root.Attributes.Add(new XmlAttributeNode("y", "0", a, "p"));
            var inner = new XmlElementNode("e", "urn:b", "p");
            var child = new XmlElementNode("c");
            child.Attributes.Add(new XmlAttributeNode("y", "1", a, "p"));
            inner.Children.Add(child);
            root.Children.Add(inner);

            Write(root.WriteTo).Should().Be(
                "<p:r xmlns:p=\"urn:a\" p:y=\"0\"><p:e xmlns:p=\"urn:b\"><c xmlns:p=\"urn:a\" p:y=\"1\"/></p:e></p:r>");
        }

        [TestMethod]
        public void DuplicateCheck_FewAttributesTwoPrefixesOfOneUri_FindsTheDuplicate()
        {
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                writer.WriteNamespaceDeclaration("p", "urn:a");
                writer.WriteNamespaceDeclaration("q", "urn:a");
                writer.WriteAttributeString("p", "x", "urn:a", "1");
                writer.WriteAttributeString("q", "x", "urn:a", "2");
            }).Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DuplicateCheck_FewAttributesOneLocalNameInDifferentNamespaces_WritesEveryAttribute()
        {
            XmlWriterHarness.ToXml(writer =>
            {
                writer.WriteStartElement("r");
                writer.WriteAttributeString("p", "x", "urn:a", "1");
                writer.WriteAttributeString("q", "x", "urn:b", "2");
                writer.WriteAttributeString("s", "x", "urn:bb", "3");
                writer.WriteAttributeString("xml", "x", null, "4");
                writer.WriteAttributeString("x", "5");
                writer.WriteEndElement();
            }).Should().Be(
                "<r xmlns:p=\"urn:a\" p:x=\"1\" xmlns:q=\"urn:b\" q:x=\"2\" xmlns:s=\"urn:bb\" s:x=\"3\" xml:x=\"4\" x=\"5\"/>");
        }

        [TestMethod]
        public void DuplicateCheck_XmlPrefixAndABindingOfTheXmlNamespace_FindsTheDuplicate()
        {
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                writer.WriteAttributeString("xml", "lang", null, "en");
                writer.WriteAttributeString("xml", "lang", "http://www.w3.org/XML/1998/namespace", "fr");
            }).Should().Be("Duplicate attribute.");
        }

        [TestMethod]
        public void DuplicateCheck_XmlAttributeBeforeAndAfterTheXmlPrefixIsDeclared_FindsTheDuplicate()
        {
            // The first attribute is in the xml namespace with no binding; the second through the declaration of xml.
            XmlWriterHarness.ThrownMessage(writer =>
            {
                writer.WriteStartElement("r");
                writer.WriteAttributeString("xml", "lang", null, "en");
                writer.WriteNamespaceDeclaration("xml", "http://www.w3.org/XML/1998/namespace");
                writer.WriteAttributeString("xml", "lang", "http://www.w3.org/XML/1998/namespace", "fr");
            }).Should().Be("Duplicate attribute.");
        }

        #endregion

        #region Private Methods

        private static void Materialize(XmlNode node)
        {
            if (node is XmlElementNode element)
            {
                _ = element.Attributes.Count;
                foreach (var child in element.Children)
                {
                    Materialize(child);
                }
            }
        }

        private static string Write(Action<Utf8XmlWriter> write)
        {
            var output = new ArrayBufferWriter<byte>();
            using (var writer = new Utf8XmlWriter(output, new XmlWriterOptions { OmitXmlDeclaration = true }))
            {
                write(writer);
            }

            return Encoding.UTF8.GetString(output.WrittenSpan);
        }

        #endregion

    }

}
