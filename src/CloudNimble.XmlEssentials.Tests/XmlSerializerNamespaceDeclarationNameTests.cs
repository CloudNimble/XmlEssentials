using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Covers members and discriminators mapped to an attribute name that is a namespace declaration: <c>xmlns</c>, or
    /// any name in the <c>xmlns</c> namespace. A declaration is not a value, so a type that maps one is refused when it
    /// is bound.
    /// </summary>
    [TestClass]
    public class XmlSerializerNamespaceDeclarationNameTests
    {

        #region Fields

        private static readonly XmlSerializerOptions Bare = new() { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void AttributeMember_NamedXmlns_IsRefusedWhenTheTypeIsBound()
        {
            const string message = "The attribute name 'xmlns' of 'CloudNimble.XmlEssentials.Tests.POCOs.XmlnsAttributeHolder.Namespace' declares a namespace. Set another name with [XmlAttributeAttribute].";
            FluentActions.Invoking(() => XmlSerializer.Serialize(new XmlnsAttributeHolder { Namespace = "urn:a" }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
            FluentActions.Invoking(() => XmlSerializer.Deserialize<XmlnsAttributeHolder>("<XmlnsAttributeHolder xmlns=\"urn:a\"/>", Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
        }

        [TestMethod]
        public void AttributeMember_NamedXmlnsByTheNamingPolicy_IsRefused()
        {
            var camel = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, PropertyNamingPolicy = XmlNamingPolicy.CamelCase };
            FluentActions.Invoking(() => XmlSerializer.Serialize(new XmlnsNamedAttributeHolder { Xmlns = "urn:a" }, camel))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be("The attribute name 'xmlns' of 'CloudNimble.XmlEssentials.Tests.POCOs.XmlnsNamedAttributeHolder.Xmlns' declares a namespace. Set another name with [XmlAttributeAttribute].");
        }

        [TestMethod]
        public void AttributeMember_NamedXmlnsInAnotherCase_IsAnOrdinaryAttribute()
        {
            const string xml = "<XmlnsNamedAttributeHolder Xmlns=\"urn:a\"/>";
            XmlSerializer.Serialize(new XmlnsNamedAttributeHolder { Xmlns = "urn:a" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<XmlnsNamedAttributeHolder>(xml, Bare)!.Xmlns.Should().Be("urn:a");
        }

        [TestMethod]
        public void AttributeMember_InTheXmlnsNamespace_IsRefused()
        {
            const string message = "The attribute name 'xmlns:a' of 'CloudNimble.XmlEssentials.Tests.POCOs.XmlnsNamespaceAttributeHolder.Namespace' declares a namespace. Set another name with [XmlAttributeAttribute].";
            FluentActions.Invoking(() => XmlSerializer.Serialize(new XmlnsNamespaceAttributeHolder { Namespace = "urn:a" }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
            FluentActions.Invoking(() => XmlSerializer.Deserialize<XmlnsNamespaceAttributeHolder>("<XmlnsNamespaceAttributeHolder xmlns:a=\"urn:a\"/>", Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
        }

        [TestMethod]
        public void AttributeMember_NamedXmlnsInANamespaceOfItsOwn_IsAnOrdinaryAttribute()
        {
            const string xml = "<ForeignXmlnsAttributeHolder xmlns:ns1=\"urn:x\" ns1:xmlns=\"v\"/>";
            XmlSerializer.Serialize(new ForeignXmlnsAttributeHolder { Value = "v" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<ForeignXmlnsAttributeHolder>(xml, Bare)!.Value.Should().Be("v");
        }

        [TestMethod]
        public void Discriminator_NamedXmlns_IsRefusedWhenTheTypeIsBound()
        {
            const string message = "[XmlPolymorphicAttribute] on 'CloudNimble.XmlEssentials.Tests.POCOs.XmlnsDiscriminatedShape' names the discriminator attribute 'xmlns', which declares a namespace. Set another TypeDiscriminatorPropertyName.";
            FluentActions.Invoking(() => XmlSerializer.Serialize<XmlnsDiscriminatedShape>(new XmlnsDiscriminatedCircle { Radius = 2 }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
            FluentActions.Invoking(() => XmlSerializer.Deserialize<XmlnsDiscriminatedShape>("<XmlnsDiscriminatedShape xmlns=\"circle\"/>", Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
        }

        #endregion

    }

}
