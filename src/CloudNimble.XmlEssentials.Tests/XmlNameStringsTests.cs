using System;
using System.Linq;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Tests <see cref="XmlNameStrings"/>, which gives every node of a tree that carries the same name the same string.
    /// </summary>
    [TestClass]
    public class XmlNameStringsTests
    {

        #region Public Methods

        [TestMethod]
        public void Get_MoreDistinctNamesThanThePlacesOfTheFirstCheck_GivesTheSameStringForTheSameBytes()
        {
            var strings = new XmlNameStrings();
            var names = Enumerable.Range(0, 200).Select(i => Encoding.UTF8.GetBytes($"urn:{i}")).ToArray();
            var first = names.Select(name => strings.Get(name)).ToArray();

            for (var i = 0; i < names.Length; i++)
            {
                first[i].Should().Be($"urn:{i}");
                strings.Get(names[i]).Should().BeSameAs(first[i]);
            }
        }

        [TestMethod]
        public void Get_NameOutsideAscii_GivesTheSameString()
        {
            var strings = new XmlNameStrings();
            var name = Encoding.UTF8.GetBytes("ünïcødé");

            var first = strings.Get(name);

            first.Should().Be("ünïcødé");
            strings.Get(name).Should().BeSameAs(first);
        }

        [TestMethod]
        public void Get_NoBytes_IsTheEmptyString()
        {
            new XmlNameStrings().Get([]).Should().BeSameAs(string.Empty);
        }

        [TestMethod]
        public void Parse_ChildrenInManyNamespacesInTurn_ShareOneStringForEachNamespace()
        {
            // Eighty namespaces are more than the first check holds, so every child would get a string of its own.
            var xml = new StringBuilder("<r");
            for (var i = 0; i < 80; i++)
            {
                xml.Append($" xmlns:p{i}=\"urn:{i}\"");
            }

            xml.Append('>');
            for (var i = 0; i < 160; i++)
            {
                xml.Append($"<p{i % 80}:x/>");
            }

            var root = (XmlElementNode)XmlNode.Parse(xml.Append("</r>").ToString());
            var children = root.Children.Cast<XmlElementNode>().ToArray();

            for (var i = 0; i < 80; i++)
            {
                children[i].NamespaceUri.Should().Be($"urn:{i}");
                children[i + 80].NamespaceUri.Should().BeSameAs(children[i].NamespaceUri);
            }
        }

        [TestMethod]
        public void CloneNode_ChildrenInManyNamespacesInTurn_ShareOneStringForEachNamespace()
        {
            var xml = new StringBuilder("<r");
            for (var i = 0; i < 80; i++)
            {
                xml.Append($" xmlns:p{i}=\"urn:{i}\"");
            }

            xml.Append('>');
            for (var i = 0; i < 160; i++)
            {
                xml.Append($"<p{i % 80}:x/>");
            }

            using var document = XmlDocument.Parse(xml.Append("</r>").ToString());
            var root = (XmlElementNode)document.RootElement.CloneNode();
            var children = root.Children.Cast<XmlElementNode>().ToArray();

            for (var i = 0; i < 80; i++)
            {
                children[i + 80].NamespaceUri.Should().BeSameAs(children[i].NamespaceUri);
            }
        }

        #endregion

    }

}
