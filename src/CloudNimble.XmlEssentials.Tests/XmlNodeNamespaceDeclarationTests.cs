using System.Buffers;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Covers namespace declarations held as attributes of an element node: <see cref="XmlElementNode.SetAttribute"/> finds a
    /// declaration by the prefix it declares, however its name is written, and a declaration of the element's own prefix
    /// that names another namespace than the element's is refused when the element is written, as the writer refuses it.
    /// </summary>
    [TestClass]
    public class XmlNodeNamespaceDeclarationTests
    {

        #region Fields

        private const string DefaultInUse = "A namespace declaration cannot change the default namespace that this start tag already uses.";
        private const string PrefixInUse = "A namespace declaration cannot rebind a prefix that this start tag already uses.";
        private const string X = "http://www.w3.org/2000/xmlns/";

        #endregion

        #region Public Methods

        [TestMethod]
        public void SetAttribute_OfTheDefaultDeclaration_SetsTheOneAParsedElementHas()
        {
            var element = (XmlElementNode)XmlNode.Parse("<p:r xmlns:p=\"urn:p\" xmlns=\"urn:old\"/>");
            var parsed = element.Attributes[1];
            element.SetAttribute("xmlns", "urn:new").Should().BeSameAs(parsed);
            element.Attributes.Count.Should().Be(2);
            element.ToString().Should().Be("<p:r xmlns:p=\"urn:p\" xmlns=\"urn:new\"/>");
        }

        [TestMethod]
        public void SetAttribute_OfTheDefaultDeclaration_WithTheValueItHas_WritesItOnce()
        {
            var element = (XmlElementNode)XmlNode.Parse("<r xmlns=\"urn:a\"/>");
            element.SetAttribute("xmlns", "urn:a");
            element.Attributes.Count.Should().Be(1);
            element.ToString().Should().Be("<r xmlns=\"urn:a\"/>");
        }

        [TestMethod]
        public void SetAttribute_OfAPrefixDeclaration_InTheXmlnsNamespace_SetsTheOneAParsedElementHas()
        {
            var element = (XmlElementNode)XmlNode.Parse("<r xmlns:q=\"urn:old\"/>");
            var parsed = element.Attributes[0];
            element.SetAttribute("q", "urn:new", X).Should().BeSameAs(parsed);
            element.Attributes.Count.Should().Be(1);
            element.ToString().Should().Be("<r xmlns:q=\"urn:new\"/>");
        }

        [TestMethod]
        public void SetAttribute_OfTheDefaultDeclaration_SetsOneThatWasAddedWithNoNamespace()
        {
            var element = new XmlElementNode("r", "urn:a", "p");
            var added = element.SetAttribute("xmlns", "urn:old");
            element.SetAttribute("xmlns", "urn:new", X).Should().BeSameAs(added);
            element.Attributes.Count.Should().Be(1);
            element.ToString().Should().Be("<p:r xmlns:p=\"urn:a\" xmlns=\"urn:new\"/>");
        }

        [TestMethod]
        public void SetAttribute_OfANewPrefixDeclaration_InTheXmlnsNamespace_IsWrittenAsADeclaration()
        {
            var element = new XmlElementNode("r");
            element.SetAttribute("q", "urn:q", X);
            element.Add(new XmlElementNode("c", "urn:q", "q"));
            element.ToString().Should().Be("<r xmlns:q=\"urn:q\"><q:c/></r>");
        }

        [TestMethod]
        public void DefaultDeclaration_ThatDisagreesWithTheElementsNamespace_IsRefusedWhenWritten()
        {
            var noNamespace = new XmlElementNode("r");
            noNamespace.SetAttribute("xmlns", "urn:x");
            FluentActions.Invoking(() => noNamespace.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(DefaultInUse);

            var other = new XmlElementNode("r", "urn:a");
            other.SetAttribute("xmlns", "urn:x");
            FluentActions.Invoking(() => other.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(DefaultInUse);

            var reset = (XmlElementNode)XmlNode.Parse("<r xmlns=\"urn:old\"/>");
            reset.SetAttribute("xmlns", "urn:new");
            FluentActions.Invoking(() => reset.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(DefaultInUse);
        }

        [TestMethod]
        public void Element_MovedToAnotherNamespace_WithItsOldDeclaration_IsRefusedWhenWritten()
        {
            var unprefixed = (XmlElementNode)XmlNode.Parse("<r xmlns=\"urn:old\"/>");
            unprefixed.NamespaceUri = "urn:new";
            FluentActions.Invoking(() => unprefixed.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(DefaultInUse);

            var none = (XmlElementNode)XmlNode.Parse("<r xmlns=\"urn:old\"/>");
            none.NamespaceUri = "";
            FluentActions.Invoking(() => none.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(DefaultInUse);

            var prefixed = (XmlElementNode)XmlNode.Parse("<p:r xmlns:p=\"urn:old\"/>");
            prefixed.NamespaceUri = "urn:new";
            FluentActions.Invoking(() => prefixed.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(PrefixInUse);

            var rebound = (XmlElementNode)XmlNode.Parse("<p:r xmlns:p=\"urn:old\"/>");
            rebound.SetAttribute("p", "urn:new", X);
            FluentActions.Invoking(() => rebound.ToString()).Should().ThrowExactly<XmlException>().Which.Message.Should().Be(PrefixInUse);
        }

        [TestMethod]
        public void Element_MovedToAnotherNamespace_WithItsDeclaration_IsWrittenInIt()
        {
            var both = (XmlElementNode)XmlNode.Parse("<r xmlns=\"urn:old\"/>");
            both.NamespaceUri = "urn:new";
            both.SetAttribute("xmlns", "urn:new");
            both.ToString().Should().Be("<r xmlns=\"urn:new\"/>");

            var removed = (XmlElementNode)XmlNode.Parse("<p:r xmlns:p=\"urn:old\" a=\"1\"/>");
            removed.NamespaceUri = "urn:new";
            removed.Attributes.RemoveAt(0);
            removed.ToString().Should().Be("<p:r xmlns:p=\"urn:new\" a=\"1\"/>");
        }

        [TestMethod]
        public void Declaration_ThatAgreesWithTheElementsNamespace_IsWritten()
        {
            var element = new XmlElementNode("r", "urn:a");
            element.SetAttribute("xmlns", "urn:a");
            element.ToString().Should().Be("<r xmlns=\"urn:a\"/>");

            var none = new XmlElementNode("r");
            none.SetAttribute("xmlns", "");
            none.ToString().Should().Be("<r xmlns=\"\"/>");
        }

        [TestMethod]
        public void Declaration_ThatDisagreesWithTheElementsNamespace_LeavesTheElementInItsNamespaceWhenValidationIsSkipped()
        {
            var element = new XmlElementNode("r");
            element.SetAttribute("xmlns", "urn:x");
            var buffer = new ArrayBufferWriter<byte>();
            using (var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { SkipValidation = true, OmitXmlDeclaration = true }))
            {
                element.WriteTo(writer);
            }

            Encoding.UTF8.GetString(buffer.WrittenSpan).Should().Be("<r xmlns=\"\"/>");
        }

        #endregion

    }

}
