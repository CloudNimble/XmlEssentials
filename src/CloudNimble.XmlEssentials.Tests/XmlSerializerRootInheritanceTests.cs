using System;
using System.Collections.Generic;
using System.Reflection;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// <see cref="XmlRootAttribute"/> names only the type it is applied to. A type derived from one it names is
    /// named for itself wherever its type names an element, as <c>System.Xml.Serialization.XmlSerializer</c> names
    /// it (probed on .NET 11: a class with no attribute under <c>[XmlRoot("rss")]</c> is written as its own name, in
    /// no namespace, at the root, in a collection, and as a member). <see cref="XmlRootAttribute.InheritNamespace"/> puts
    /// the document element of a derived type in the namespace of its base type's document element.
    /// </summary>
    [TestClass]
    public class XmlSerializerRootInheritanceTests
    {

        #region Fields

        private const string XsiNamespace = "http://www.w3.org/2001/XMLSchema-instance";
        private static readonly XmlSerializerOptions Bare = new() { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void AttributeUsage_SaysTheAttributeIsNotInherited()
        {
            var usage = typeof(XmlRootAttribute).GetCustomAttribute<AttributeUsageAttribute>()!;
            usage.Inherited.Should().BeFalse();
            typeof(RssFeed).GetCustomAttribute<XmlRootAttribute>(inherit: true).Should().BeNull();
        }

        [TestMethod]
        public void DerivedType_AtTheRoot_IsNamedForItself()
        {
            XmlSerializer.Serialize(new RssBase { Title = "t" }, Bare).Should().Be("<rss><Title>t</Title></rss>");

            const string xml = "<RssFeed><Title>t</Title><Extra>e</Extra></RssFeed>";
            XmlSerializer.Serialize(new RssFeed { Title = "t", Extra = "e" }, Bare).Should().Be(xml);
            var read = XmlSerializer.Deserialize<RssFeed>(xml, Bare)!;
            (read.Title, read.Extra).Should().Be(("t", "e"));
        }

        [TestMethod]
        public void DerivedType_DoesNotReadTheElementOfItsBase()
        {
            var act = () => XmlSerializer.Deserialize<RssFeed>("<rss><Title>t</Title></rss>", Bare);
            act.Should().Throw<XmlException>().Which.Message.Should().Be("The root element does not match 'RssFeed'. Path: /RssFeed | LineNumber: 1 | BytePositionInLine: 6.");
        }

        [TestMethod]
        public void DerivedType_DoesNotTakeTheNamespaceOfItsBase()
        {
            Bare.GetTypeInfo(typeof(NamespacedRssBase)).RootName.Should().Be(new XmlName("rss", "urn:base"));
            Bare.GetTypeInfo(typeof(NamespacedRssFeed)).RootName.Should().Be(new XmlName("NamespacedRssFeed"));

            const string xml = "<NamespacedRssFeed><Title>t</Title></NamespacedRssFeed>";
            XmlSerializer.Serialize(new NamespacedRssFeed { Title = "t" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<NamespacedRssFeed>(xml, Bare)!.Title.Should().Be("t");
            XmlSerializer.Serialize<NamespacedRssFeed?>(null, Bare).Should().Be($"<NamespacedRssFeed xmlns:xsi=\"{XsiNamespace}\" xsi:nil=\"true\"/>");

            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            options.GetTypeInfo(typeof(NamespacedRssFeed)).RootName.Should().Be(new XmlName("NamespacedRssFeed", "urn:default"));
            options.GetTypeInfo(typeof(NamespacedRssBase)).RootName.Should().Be(new XmlName("rss", "urn:base"));
        }

        [TestMethod]
        public void DerivedType_OfAClosedGenericType_IsNamedForItself()
        {
            XmlSerializer.Serialize(new GenericRssBase<int> { Value = 1 }, Bare).Should().Be("<gen><Value>1</Value></gen>");
            XmlSerializer.Serialize(new Int32RssFeed { Value = 1 }, Bare).Should().Be("<Int32RssFeed><Value>1</Value></Int32RssFeed>");
        }

        [TestMethod]
        public void DerivedType_InACollectionAtTheRoot_NamesTheItemsAndTheCollection()
        {
            const string xml = "<ArrayOfRssFeed><RssFeed><Title>a</Title><Extra>1</Extra></RssFeed><RssFeed><Title>b</Title><Extra>2</Extra></RssFeed></ArrayOfRssFeed>";
            XmlSerializer.Serialize(new List<RssFeed> { new() { Title = "a", Extra = "1" }, new() { Title = "b", Extra = "2" } }, Bare).Should().Be(xml);
            XmlSerializer.Serialize(new[] { new RssFeed { Title = "a", Extra = "1" }, new RssFeed { Title = "b", Extra = "2" } }, Bare).Should().Be(xml);
            Array.ConvertAll(XmlSerializer.Deserialize<RssFeed[]>(xml, Bare)!, feed => feed.Title).Should().Equal("a", "b");

            XmlSerializer.Serialize(new List<RssBase> { new() { Title = "a" } }, Bare).Should().Be("<ArrayOfRss><rss><Title>a</Title></rss></ArrayOfRss>");
            XmlSerializer.Serialize(new List<Int32RssFeed> { new() { Value = 1 } }, Bare).Should().Be("<ArrayOfInt32RssFeed><Int32RssFeed><Value>1</Value></Int32RssFeed></ArrayOfInt32RssFeed>");
        }

        [TestMethod]
        public void DerivedType_AsAMember_AnItem_AChoice_AndUnderXsiType_IsNamedForItself()
        {
            var holder = new RssFeedHolder
            {
                Chosen = new RssFeed { Title = "c", Extra = "1" },
                Feed = new RssFeed { Title = "f", Extra = "2" },
                Feeds = [new RssFeed { Title = "i", Extra = "3" }],
                Poly = new PolyRssFeed { Title = "p", Extra = "4" },
            };
            const string xml = "<RssFeedHolder><RssFeed><Title>c</Title><Extra>1</Extra></RssFeed><Feed><Title>f</Title><Extra>2</Extra></Feed>"
                + "<Feeds><RssFeed><Title>i</Title><Extra>3</Extra></RssFeed></Feeds>"
                + $"<Poly xmlns:xsi=\"{XsiNamespace}\" xsi:type=\"PolyRssFeed\"><Title>p</Title><Extra>4</Extra></Poly></RssFeedHolder>";
            XmlSerializer.Serialize(holder, Bare).Should().Be(xml);
            var read = XmlSerializer.Deserialize<RssFeedHolder>(xml, Bare)!;
            read.Chosen.Should().BeOfType<RssFeed>();
            read.Poly.Should().BeOfType<PolyRssFeed>();
            XmlSerializer.Serialize(read, Bare).Should().Be(xml);

            const string chosenBase = "<RssFeedHolder><rss><Title>b</Title></rss><Feed><Title>f</Title><Extra>2</Extra></Feed><Feeds/>"
                + "<Poly><Title>p</Title></Poly></RssFeedHolder>";
            var held = new RssFeedHolder { Chosen = new RssBase { Title = "b" }, Feed = holder.Feed, Poly = new PolyRssBase { Title = "p" } };
            XmlSerializer.Serialize(held, Bare).Should().Be(chosenBase);
            XmlSerializer.Deserialize<RssFeedHolder>(chosenBase, Bare)!.Chosen.Should().BeOfType<RssBase>();
        }

        [TestMethod]
        public void DerivedType_UnderXsiType_AtTheRoot_IsNamedForTheDeclaredType()
        {
            const string declared = $"<poly xmlns:xsi=\"{XsiNamespace}\" xsi:type=\"PolyRssFeed\"><Title>p</Title><Extra>x</Extra></poly>";
            XmlSerializer.Serialize<PolyRssBase>(new PolyRssFeed { Title = "p", Extra = "x" }, Bare).Should().Be(declared);
            XmlSerializer.Deserialize<PolyRssBase>(declared, Bare).Should().BeOfType<PolyRssFeed>().Which.Extra.Should().Be("x");

            XmlSerializer.Serialize(new PolyRssFeed { Title = "p", Extra = "x" }, Bare).Should().Be("<PolyRssFeed><Title>p</Title><Extra>x</Extra></PolyRssFeed>");
        }

        [TestMethod]
        public void InheritNamespace_DefaultsToFalse()
        {
            new XmlRootAttribute().InheritNamespace.Should().BeFalse();
            new XmlRootAttribute("rss") { InheritNamespace = true }.InheritNamespace.Should().BeTrue();
        }

        [TestMethod]
        public void InheritNamespace_TakesTheNamespaceOfTheBaseType()
        {
            Bare.GetTypeInfo(typeof(InheritingRssFeed)).RootName.Should().Be(new XmlName("InheritingRssFeed", "urn:base"));

            const string xml = "<InheritingRssFeed xmlns=\"urn:base\"><Title>t</Title><Extra>e</Extra></InheritingRssFeed>";
            XmlSerializer.Serialize(new InheritingRssFeed { Title = "t", Extra = "e" }, Bare).Should().Be(xml);
            var read = XmlSerializer.Deserialize<InheritingRssFeed>(xml, Bare)!;
            (read.Title, read.Extra).Should().Be(("t", "e"));
            XmlSerializer.Serialize<InheritingRssFeed?>(null, Bare).Should().Be($"<InheritingRssFeed xmlns=\"urn:base\" xmlns:xsi=\"{XsiNamespace}\" xsi:nil=\"true\"/>");

            // The options' default namespace does not reach a type whose base names one.
            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            options.GetTypeInfo(typeof(InheritingRssFeed)).RootName.Should().Be(new XmlName("InheritingRssFeed", "urn:base"));

            var act = () => XmlSerializer.Deserialize<InheritingRssFeed>("<InheritingRssFeed><Title>t</Title></InheritingRssFeed>", Bare);
            act.Should().Throw<XmlException>().Which.Message.Should().Be("The root element is not in namespace 'urn:base'. Path: /InheritingRssFeed | LineNumber: 1 | BytePositionInLine: 20.");
        }

        [TestMethod]
        public void InheritNamespace_TakesTheNamespace_AndNotTheNameOfTheBaseType()
        {
            Bare.GetTypeInfo(typeof(NamedInheritingRssFeed)).RootName.Should().Be(new XmlName("feed", "urn:base"));

            const string xml = "<feed xmlns=\"urn:base\"><Title>t</Title></feed>";
            XmlSerializer.Serialize(new NamedInheritingRssFeed { Title = "t" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<NamedInheritingRssFeed>(xml, Bare)!.Title.Should().Be("t");

            var act = () => XmlSerializer.Deserialize<NamedInheritingRssFeed>("<rss xmlns=\"urn:base\"><Title>t</Title></rss>", Bare);
            act.Should().Throw<XmlException>().Which.Message.Should().Be("The root element does not match 'feed'. Path: /feed | LineNumber: 1 | BytePositionInLine: 23.");

            // A naming policy names the element, and the namespace is still the base type's.
            var camel = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, ElementNamingPolicy = XmlNamingPolicy.CamelCase };
            camel.GetTypeInfo(typeof(InheritingRssFeed)).RootName.Should().Be(new XmlName("inheritingRssFeed", "urn:base"));
        }

        [TestMethod]
        public void InheritNamespace_FromABaseThatInheritsIt_TakesTheNamespaceFurtherUp()
        {
            Bare.GetTypeInfo(typeof(InheritingRssLeaf)).RootName.Should().Be(new XmlName("InheritingRssLeaf", "urn:base"));
            const string xml = "<InheritingRssLeaf xmlns=\"urn:base\"><Title>t</Title><Extra>e</Extra></InheritingRssLeaf>";
            XmlSerializer.Serialize(new InheritingRssLeaf { Title = "t", Extra = "e" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<InheritingRssLeaf>(xml, Bare)!.Extra.Should().Be("e");

            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            options.GetTypeInfo(typeof(InheritingRssLeaf)).RootName.Should().Be(new XmlName("InheritingRssLeaf", "urn:base"));
        }

        [TestMethod]
        public void InheritNamespace_FromABaseWithNoAttribute_TakesTheDefaultNamespace()
        {
            // The base type has no attribute, so its document element is in the options' default namespace, and the
            // namespace of the type above it is not reached.
            Bare.GetTypeInfo(typeof(PlainRssLeaf)).RootName.Should().Be(new XmlName("PlainRssLeaf"));
            XmlSerializer.Serialize(new PlainRssLeaf { Title = "t" }, Bare).Should().Be("<PlainRssLeaf><Title>t</Title></PlainRssLeaf>");

            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            options.GetTypeInfo(typeof(PlainRssMiddle)).RootName.Should().Be(new XmlName("PlainRssMiddle", "urn:default"));
            options.GetTypeInfo(typeof(PlainRssLeaf)).RootName.Should().Be(new XmlName("PlainRssLeaf", "urn:default"));
            const string xml = "<PlainRssLeaf xmlns=\"urn:default\"><Title>t</Title></PlainRssLeaf>";
            XmlSerializer.Serialize(new PlainRssLeaf { Title = "t" }, options).Should().Be(xml);
            XmlSerializer.Deserialize<PlainRssLeaf>(xml, options)!.Title.Should().Be("t");
        }

        [TestMethod]
        public void InheritNamespace_FromABaseThatNamesNoNamespace_TakesTheDefaultNamespace()
        {
            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            Bare.GetTypeInfo(typeof(UnnamespacedInheritingFeed)).RootName.Should().Be(new XmlName("UnnamespacedInheritingFeed"));
            options.GetTypeInfo(typeof(UnnamespacedInheritingFeed)).RootName.Should().Be(new XmlName("UnnamespacedInheritingFeed", "urn:default"));
            XmlSerializer.Serialize(new UnnamespacedInheritingFeed { Title = "t" }, options).Should().Be("<UnnamespacedInheritingFeed xmlns=\"urn:default\"><Title>t</Title></UnnamespacedInheritingFeed>");
        }

        [TestMethod]
        public void InheritNamespace_FromABaseInNoNamespace_IsInNoNamespace_WhateverTheDefaultNamespace()
        {
            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };
            options.GetTypeInfo(typeof(EmptyNamespaceInheritingFeed)).RootName.Should().Be(new XmlName("EmptyNamespaceInheritingFeed"));
            const string xml = "<EmptyNamespaceInheritingFeed><Title>t</Title></EmptyNamespaceInheritingFeed>";
            XmlSerializer.Serialize(new EmptyNamespaceInheritingFeed { Title = "t" }, options).Should().Be(xml);
            XmlSerializer.Deserialize<EmptyNamespaceInheritingFeed>(xml, options)!.Title.Should().Be("t");
        }

        [TestMethod]
        public void InheritNamespace_WithANullNamespace_TakesTheNamespaceOfTheBaseType()
        {
            Bare.GetTypeInfo(typeof(NullNamespaceInheritingFeed)).RootName.Should().Be(new XmlName("NullNamespaceInheritingFeed", "urn:base"));
        }

        [TestMethod]
        public void InheritNamespace_FromAClosedGenericBase_TakesItsNamespace()
        {
            Bare.GetTypeInfo(typeof(Int32InheritingFeed)).RootName.Should().Be(new XmlName("Int32InheritingFeed", "urn:gen"));
            XmlSerializer.Serialize(new Int32InheritingFeed { Value = 1 }, Bare).Should().Be("<Int32InheritingFeed xmlns=\"urn:gen\"><Value>1</Value></Int32InheritingFeed>");
        }

        [TestMethod]
        public void InheritNamespace_WithANamespace_IsRefused()
        {
            var both = () => Bare.GetTypeInfo(typeof(NamespaceAndInheritingFeed));
            both.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
                $"The type '{typeof(NamespaceAndInheritingFeed)}' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace.");

            var empty = () => XmlSerializer.Serialize(new EmptyNamespaceAndInheritingFeed(), Bare);
            empty.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
                $"The type '{typeof(EmptyNamespaceAndInheritingFeed)}' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace.");
        }

        [TestMethod]
        public void InheritNamespace_WithNoBaseClass_IsRefused()
        {
            static string Refused(Type type) => $"The type '{type}' sets XmlRootAttribute.InheritNamespace and has no base class. Remove InheritNamespace.";

            var baseless = () => Bare.GetTypeInfo(typeof(BaselessInheritingFeed));
            baseless.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Refused(typeof(BaselessInheritingFeed)));
            var point = () => XmlSerializer.Serialize(new InheritingRssPoint { X = 1 }, Bare);
            point.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Refused(typeof(InheritingRssPoint)));
            var nullablePoint = () => XmlSerializer.Serialize<InheritingRssPoint?>(new InheritingRssPoint { X = 1 }, Bare);
            nullablePoint.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Refused(typeof(InheritingRssPoint)));
            var shape = () => Bare.GetTypeInfo(typeof(IInheritingRssShape));
            shape.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Refused(typeof(IInheritingRssShape)));

            // A type that inherits the namespace of a type that is refused is refused for that type.
            var leaf = () => Bare.GetTypeInfo(typeof(BaselessInheritingLeaf));
            leaf.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Refused(typeof(BaselessInheritingFeed)));
        }

        [TestMethod]
        public void InheritNamespace_TakesThePrefixTheBaseTypeDeclaresForIt()
        {
            // XmlNamespaceDeclarationAttribute is inherited, so the prefix the base declares for the namespace is
            // declared on the derived type's document element too, and that element is written with it. The members
            // are in no namespace, as the base type's are.
            XmlSerializer.Serialize(new PrefixedRssBase { Title = "t" }, Bare).Should().Be("<p:rss xmlns:p=\"urn:p\"><Title>t</Title></p:rss>");
            const string xml = "<p:PrefixedInheritingFeed xmlns:p=\"urn:p\"><Title>t</Title></p:PrefixedInheritingFeed>";
            XmlSerializer.Serialize(new PrefixedInheritingFeed { Title = "t" }, Bare).Should().Be(xml);
            XmlSerializer.Deserialize<PrefixedInheritingFeed>(xml, Bare)!.Title.Should().Be("t");
        }

        [TestMethod]
        public void InheritNamespace_InACollectionAtTheRoot_IsTheNamespaceOfTheItems_AsANamedNamespaceIs()
        {
            const string inherited = "<ArrayOfInheritingRssFeed><InheritingRssFeed xmlns=\"urn:base\"><Title>a</Title><Extra>1</Extra></InheritingRssFeed></ArrayOfInheritingRssFeed>";
            const string named = "<ArrayOfExplicitRssFeed><ExplicitRssFeed xmlns=\"urn:base\"><Title>a</Title><Extra>1</Extra></ExplicitRssFeed></ArrayOfExplicitRssFeed>";
            XmlSerializer.Serialize(new List<InheritingRssFeed> { new() { Title = "a", Extra = "1" } }, Bare).Should().Be(inherited);
            XmlSerializer.Serialize(new List<ExplicitRssFeed> { new() { Title = "a", Extra = "1" } }, Bare).Should().Be(named);
            XmlSerializer.Deserialize<List<InheritingRssFeed>>(inherited, Bare)!.ConvertAll(feed => feed.Extra).Should().Equal("1");
        }

        [TestMethod]
        public async System.Threading.Tasks.Task InheritNamespace_InAStreamOfValues_IsTheNamespaceOfTheSequence_AsANamedNamespaceIs()
        {
            static async IAsyncEnumerable<T> Values<T>(params T[] values)
            {
                foreach (var value in values)
                {
                    await System.Threading.Tasks.Task.Yield();
                    yield return value;
                }
            }

            using var inherited = new System.IO.MemoryStream();
            await XmlSerializer.SerializeAsyncEnumerable(inherited, Values(new InheritingRssFeed { Title = "a", Extra = "1" }), Bare);
            using var named = new System.IO.MemoryStream();
            await XmlSerializer.SerializeAsyncEnumerable(named, Values(new ExplicitRssFeed { Title = "a", Extra = "1" }), Bare);
            System.Text.Encoding.UTF8.GetString(inherited.ToArray()).Should().Be("<ArrayOfInheritingRssFeed xmlns=\"urn:base\"><InheritingRssFeed><Title>a</Title><Extra>1</Extra></InheritingRssFeed></ArrayOfInheritingRssFeed>");
            System.Text.Encoding.UTF8.GetString(named.ToArray()).Should().Be("<ArrayOfExplicitRssFeed xmlns=\"urn:base\"><ExplicitRssFeed><Title>a</Title><Extra>1</Extra></ExplicitRssFeed></ArrayOfExplicitRssFeed>");
        }

        [TestMethod]
        public void InheritNamespace_AsAMember_AnItem_AChoice_AndADerivedType_IsNotConsulted_AsANamedNamespaceIsNot()
        {
            // An element that is not the document element is in the namespace its member or derived type attribute
            // names, so a type's root namespace, named or inherited, is not used there.
            var holder = new InheritingRssFeedHolder
            {
                Chosen = new InheritingRssFeed { Title = "c", Extra = "1" },
                Explicit = new ExplicitRssFeed { Title = "x", Extra = "2" },
                Feed = new InheritingRssFeed { Title = "f", Extra = "3" },
                Feeds = [new InheritingRssFeed { Title = "i", Extra = "4" }],
                Named = new ElementNamedInheritingFeed { Title = "n" },
                Poly = new PolyInheritingFeed { Title = "p", Extra = "e" },
            };
            const string xml = "<InheritingRssFeedHolder><InheritingRssFeed><Title>c</Title><Extra>1</Extra></InheritingRssFeed><Explicit><Title>x</Title><Extra>2</Extra></Explicit>"
                + "<Feed><Title>f</Title><Extra>3</Extra></Feed><Feeds><InheritingRssFeed><Title>i</Title><Extra>4</Extra></InheritingRssFeed></Feeds><feed><Title>n</Title></feed>"
                + $"<Poly xmlns:xsi=\"{XsiNamespace}\" xsi:type=\"PolyInheritingFeed\"><Title>p</Title><Extra>e</Extra></Poly></InheritingRssFeedHolder>";
            XmlSerializer.Serialize(holder, Bare).Should().Be(xml);
            var read = XmlSerializer.Deserialize<InheritingRssFeedHolder>(xml, Bare)!;
            read.Chosen.Should().BeOfType<InheritingRssFeed>();
            read.Named.Should().BeOfType<ElementNamedInheritingFeed>();
            read.Poly.Should().BeOfType<PolyInheritingFeed>();
            XmlSerializer.Serialize(read, Bare).Should().Be(xml);

            holder.Chosen = new ExplicitRssFeed { Title = "c", Extra = "1" };
            const string chosenNamed = "<InheritingRssFeedHolder><ExplicitRssFeed><Title>c</Title><Extra>1</Extra></ExplicitRssFeed><Explicit><Title>x</Title><Extra>2</Extra></Explicit>"
                + "<Feed><Title>f</Title><Extra>3</Extra></Feed><Feeds><InheritingRssFeed><Title>i</Title><Extra>4</Extra></InheritingRssFeed></Feeds><feed><Title>n</Title></feed>"
                + $"<Poly xmlns:xsi=\"{XsiNamespace}\" xsi:type=\"PolyInheritingFeed\"><Title>p</Title><Extra>e</Extra></Poly></InheritingRssFeedHolder>";
            XmlSerializer.Serialize(holder, Bare).Should().Be(chosenNamed);
            XmlSerializer.Deserialize<InheritingRssFeedHolder>(chosenNamed, Bare)!.Chosen.Should().BeOfType<ExplicitRssFeed>();
        }

        [TestMethod]
        public void InheritNamespace_OfADerivedType_AtTheRoot_IsUsedOnlyWhenItIsTheDeclaredType()
        {
            // Under xsi:type the document element is the declared type's; under an element name it is the derived type
            // attribute's name, in no namespace unless the attribute names one.
            const string xsiType = $"<poly xmlns=\"urn:poly\" xmlns:xsi=\"{XsiNamespace}\" xsi:type=\"PolyInheritingFeed\"><Title>p</Title><Extra>e</Extra></poly>";
            XmlSerializer.Serialize<PolyNamespacedBase>(new PolyInheritingFeed { Title = "p", Extra = "e" }, Bare).Should().Be(xsiType);
            XmlSerializer.Deserialize<PolyNamespacedBase>(xsiType, Bare).Should().BeOfType<PolyInheritingFeed>().Which.Extra.Should().Be("e");

            const string elementName = "<feed><Title>n</Title></feed>";
            XmlSerializer.Serialize<ElementNamedRssBase>(new ElementNamedInheritingFeed { Title = "n" }, Bare).Should().Be(elementName);
            XmlSerializer.Deserialize<ElementNamedRssBase>(elementName, Bare).Should().BeOfType<ElementNamedInheritingFeed>();

            XmlSerializer.Serialize(new PolyInheritingFeed { Title = "p", Extra = "e" }, Bare).Should().Be("<PolyInheritingFeed xmlns=\"urn:poly\"><Title>p</Title><Extra>e</Extra></PolyInheritingFeed>");
            XmlSerializer.Serialize(new ElementNamedInheritingFeed { Title = "n" }, Bare).Should().Be("<ElementNamedInheritingFeed xmlns=\"urn:shape\"><Title>n</Title></ElementNamedInheritingFeed>");
        }

        #endregion

    }

}
