using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The values of a dictionary whose value type has derived types. A value is written and read as an item of a
    /// collection of the same type is: with the same discriminator, the same nil, and the same refusals. Each
    /// document is read back, and what is read is written again to the same document.
    /// </summary>
    [TestClass]
    public class XmlSerializerDictionaryPolymorphismTests
    {

        #region Fields

        private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";
        private const string Xsi = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";
        private static readonly XmlSerializerOptions Bare = new() { OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void AttributeDiscriminator_IsWrittenOnTheEntry_AsOnAnItemOfACollection()
        {
            RoundTrip(
                new Dictionary<string, KindProduct?> { ["a"] = new KindBook { Title = "t", Author = "au" }, ["b"] = new KindProduct { Title = "p" }, ["n"] = null },
                "<DictionaryOfStringKindProduct><a kind=\"book\"><Title>t</Title><Author>au</Author></a><b><Title>p</Title></b><n" + Nil + "/></DictionaryOfStringKindProduct>",
                "{a=KindBook(t,au),b=KindProduct(p),n=null}");

            // The item of a collection of the same type has the same discriminator.
            XmlSerializer.Serialize(new List<KindProduct> { new KindBook { Title = "t", Author = "au" } }, Bare)
                .Should().Be("<ArrayOfKindProduct><KindProduct kind=\"book\"><Title>t</Title><Author>au</Author></KindProduct></ArrayOfKindProduct>");
        }

        [TestMethod]
        public void XsiTypeDiscriminator_IsWrittenOnTheEntry_AsOnAnItemOfACollection()
        {
            RoundTrip(
                new Dictionary<string, XsiProduct?> { ["a"] = new XsiDvd { Title = "d", Runtime = 9 }, ["b"] = new XsiProduct { Title = "p" } },
                "<DictionaryOfStringXsiProduct><a " + Xsi + " xsi:type=\"Dvd\"><Title>d</Title><Runtime>9</Runtime></a><b><Title>p</Title></b></DictionaryOfStringXsiProduct>",
                "{a=XsiDvd(d,9),b=XsiProduct(p)}");
        }

        [TestMethod]
        public void ElementNameDiscriminator_NamesTheValueElement_AndTheKeyIsWrittenInAPair()
        {
            // The element of an entry is named for its key, so a value whose element names its type is written as
            // a pair: the key in a Key element, then the element of the value.
            RoundTrip(
                new Dictionary<string, Product?> { ["a"] = new Book { Title = "t", Author = "au" }, ["Book"] = new Product { Title = "p" }, ["n"] = null },
                "<DictionaryOfStringProduct><Key>a</Key><Book><Title>t</Title><Author>au</Author></Book><Book><Title>p</Title></Book><n" + Nil + "/></DictionaryOfStringProduct>",
                "{a=Book(t,au),Book=Product(p),n=null}");

            // The key the policy makes is the key of the pair, as it is the name of the element of any other entry.
            var camel = new XmlSerializerOptions { OmitXmlDeclaration = true, DictionaryKeyPolicy = XmlNamingPolicy.CamelCase };
            RoundTrip(
                new Dictionary<string, Product?> { ["First"] = new Dvd { Title = "d", Runtime = 3 }, ["Second"] = new Product { Title = "p" } },
                "<DictionaryOfStringProduct><Key>first</Key><Dvd><Title>d</Title><Runtime>3</Runtime></Dvd><second><Title>p</Title></second></DictionaryOfStringProduct>",
                "{first=Dvd(d,3),second=Product(p)}",
                camel);

            // A key the entry already writes in a pair is the same key whatever the type of its value.
            RoundTrip(
                new Dictionary<string, Product?> { ["Not A Name"] = new Dvd { Title = "d", Runtime = 1 }, ["Also Not"] = new Product { Title = "p" } },
                "<DictionaryOfStringProduct><Key>Not A Name</Key><Dvd><Title>d</Title><Runtime>1</Runtime></Dvd><Key>Also Not</Key><Value><Title>p</Title></Value></DictionaryOfStringProduct>",
                "{Not A Name=Dvd(d,1),Also Not=Product(p)}",
                camel);
            RoundTrip(
                new Dictionary<string, Product?> { ["Key"] = new Book { Title = "b", Author = "a" } },
                "<DictionaryOfStringProduct><Key>Key</Key><Book><Title>b</Title><Author>a</Author></Book></DictionaryOfStringProduct>",
                "{Key=Book(b,a)}");
        }

        [TestMethod]
        public void ValueTypeWithAConverterOfItsOwn_IsHandedEveryValueWhole_AsForAnItemOfACollection()
        {
            // The converter writes the derived type itself, so nothing adds a discriminator or names the element.
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, Converters = { new Converters.KindProductTextConverter() } };
            RoundTrip(
                new Dictionary<string, KindProduct> { ["a"] = new KindBook { Title = "t" }, ["b"] = new KindProduct { Title = "p" } },
                "<DictionaryOfStringKindProduct><a>book:t</a><b>product:p</b></DictionaryOfStringKindProduct>",
                "{a=KindBook(t,),b=KindProduct(p)}",
                options);
            XmlSerializer.Serialize(new List<KindProduct> { new KindBook { Title = "t" } }, options)
                .Should().Be("<ArrayOfKindProduct><KindProduct>book:t</KindProduct></ArrayOfKindProduct>");
        }

        [TestMethod]
        public void KeysThatAreWrittenInAPair_HaveTheDiscriminatorOnTheValueElement()
        {
            RoundTrip(
                new Dictionary<int, KindProduct?> { [1] = new KindDvd { Title = "d", Runtime = 2 }, [2] = new KindProduct { Title = "p" }, [3] = null },
                "<DictionaryOfInt32KindProduct><Key>1</Key><Value kind=\"dvd\"><Title>d</Title><Runtime>2</Runtime></Value><Key>2</Key><Value><Title>p</Title></Value><Key>3</Key><Value" + Nil + "/></DictionaryOfInt32KindProduct>",
                "{1=KindDvd(d,2),2=KindProduct(p),3=null}");
            RoundTrip(
                new Dictionary<int, Product?> { [1] = new Dvd { Title = "d", Runtime = 2 }, [2] = new Product { Title = "p" } },
                "<DictionaryOfInt32Product><Key>1</Key><Dvd><Title>d</Title><Runtime>2</Runtime></Dvd><Key>2</Key><Value><Title>p</Title></Value></DictionaryOfInt32Product>",
                "{1=Dvd(d,2),2=Product(p)}");
        }

        [TestMethod]
        public void Members_OfEveryKindOfDictionary_WriteAndReadTheirDerivedValues()
        {
            var value = new ProductDirectory
            {
                Kinds = new Dictionary<string, KindProduct?> { ["k"] = new KindBook { Title = "b", Author = "a" } },
                Numbered = new SortedDictionary<int, Product?> { [2] = new Book { Title = "b2", Author = "w" }, [1] = new Product { Title = "p1" } },
                Products = new Dictionary<string, Product?> { ["p"] = new Dvd { Title = "d", Runtime = 5 } },
                Shapes = new Dictionary<string, KindShape> { ["s"] = new KindSquare { Label = "sq", Side = 2 } }.ToFrozenDictionary(),
                Typed = new Dictionary<string, XsiProduct> { ["t"] = new XsiBook { Title = "x", Author = "y" } },
                Views = ImmutableDictionary<string, IKindShape>.Empty.Add("v", new KindCircle { Label = "c", Radius = 1.5 }),
            };
            const string expected = "<ProductDirectory>"
                + "<Kinds><k kind=\"book\"><Title>b</Title><Author>a</Author></k></Kinds>"
                + "<Numbered><Key>1</Key><Value><Title>p1</Title></Value><Key>2</Key><Book><Title>b2</Title><Author>w</Author></Book></Numbered>"
                + "<Products><Key>p</Key><Dvd><Title>d</Title><Runtime>5</Runtime></Dvd></Products>"
                + "<Shapes><s kind=\"square\"><Label>sq</Label><Side>2</Side></s></Shapes>"
                + "<Typed><t " + Xsi + " xsi:type=\"Book\"><Title>x</Title><Author>y</Author></t></Typed>"
                + "<Views><v kind=\"circle\"><Label>c</Label><Radius>1.5</Radius></v></Views>"
                + "</ProductDirectory>";
            var xml = XmlSerializer.Serialize(value, Bare);
            xml.Should().Be(expected);
            var read = XmlSerializer.Deserialize<ProductDirectory>(xml, Bare)!;
            DescribeDirectory(read).Should().Be(
                "Kinds=Dictionary`2{k=KindBook(b,a)};Numbered=SortedDictionary`2{1=Product(p1),2=Book(b2,w)};Products=Dictionary`2{p=Dvd(d,5)};"
                + "Shapes={s=KindSquare(sq,2)};Typed=Dictionary`2{t=XsiBook(x,y)};Views=ImmutableDictionary`2{v=KindCircle(c,1.5)}");
            XmlSerializer.Serialize(read, Bare).Should().Be(expected);
        }

        [TestMethod]
        public void AbstractAndInterfaceValues_ThatNameNoDerivedType_AreRefused_AsAnItemOfACollectionIs()
        {
            FluentActions.Invoking(() => XmlSerializer.Deserialize<Dictionary<string, KindShape>>("<DictionaryOfStringKindShape><s><Label>x</Label></s></DictionaryOfStringKindShape>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    "The type 'CloudNimble.XmlEssentials.Tests.POCOs.KindShape' is abstract or an interface, so the element must identify one of its derived types. Path: /DictionaryOfStringKindShape/s | LineNumber: 1 | BytePositionInLine: 33.");
            FluentActions.Invoking(() => XmlSerializer.Deserialize<List<KindShape>>("<ArrayOfKindShape><KindShape><Label>x</Label></KindShape></ArrayOfKindShape>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    "The type 'CloudNimble.XmlEssentials.Tests.POCOs.KindShape' is abstract or an interface, so the element must identify one of its derived types. Path: /ArrayOfKindShape/KindShape[0] | LineNumber: 1 | BytePositionInLine: 30.");
        }

        [TestMethod]
        public void UnknownDerivedType_IsRefusedOnWrite_AsAnItemOfACollectionIs()
        {
            const string message = "The type 'CloudNimble.XmlEssentials.Tests.POCOs.KindTape' is not a declared derived type of 'CloudNimble.XmlEssentials.Tests.POCOs.KindProduct'.";
            FluentActions.Invoking(() => XmlSerializer.Serialize(new Dictionary<string, KindProduct> { ["a"] = new KindTape { Title = "x" } }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
            FluentActions.Invoking(() => XmlSerializer.Serialize(new Dictionary<int, KindProduct> { [1] = new KindTape { Title = "x" } }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
            FluentActions.Invoking(() => XmlSerializer.Serialize(new List<KindProduct> { new KindTape { Title = "x" } }, Bare))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(message);
        }

        [TestMethod]
        public void UnknownDiscriminator_IsRefusedOnRead_AsForAnItemOfACollection()
        {
            FluentActions.Invoking(() => XmlSerializer.Deserialize<Dictionary<string, KindProduct>>("<DictionaryOfStringKindProduct><a kind=\"toy\"><Title>t</Title></a></DictionaryOfStringKindProduct>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    "Unknown type discriminator 'toy'. Path: /DictionaryOfStringKindProduct/a | LineNumber: 1 | BytePositionInLine: 46.");
            FluentActions.Invoking(() => XmlSerializer.Deserialize<List<KindProduct>>("<ArrayOfKindProduct><KindProduct kind=\"toy\"><Title>t</Title></KindProduct></ArrayOfKindProduct>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    "Unknown type discriminator 'toy'. Path: /ArrayOfKindProduct/KindProduct[0] | LineNumber: 1 | BytePositionInLine: 45.");
        }

        [TestMethod]
        public void UnknownDerivedType_ThatFallsBackToTheBaseType_IsWrittenAsTheBaseType()
        {
            var xml = XmlSerializer.Serialize(new Dictionary<string, FallbackProduct> { ["a"] = new FallbackTape { Title = "x" }, ["b"] = new FallbackBook { Title = "y", Author = "z" } }, Bare);
            xml.Should().Be("<DictionaryOfStringFallbackProduct><a><Title>x</Title></a><b kind=\"book\"><Title>y</Title><Author>z</Author></b></DictionaryOfStringFallbackProduct>");
            Describe(XmlSerializer.Deserialize<Dictionary<string, FallbackProduct>>(xml, Bare)).Should().Be("{a=FallbackProduct(x),b=FallbackBook(y,z)}");
        }

        [TestMethod]
        public void DerivedTypeAsTheValueType_IsWrittenAsItself_AndTheTypesBelowItWithTheirDiscriminator()
        {
            RoundTrip(
                new Dictionary<string, TierBook> { ["b"] = new TierBook { Title = "t", Author = "a" }, ["c"] = new TierAudioBook { Title = "u", Author = "v", Minutes = 7 } },
                "<DictionaryOfStringTierBook><b><Title>t</Title><Author>a</Author></b><c kind=\"audio\"><Title>u</Title><Author>v</Author><Minutes>7</Minutes></c></DictionaryOfStringTierBook>",
                "{b=TierBook(t,a),c=TierAudioBook(u,v,7)}");

            // A type beside the declared type is known, and the wrong one for it.
            FluentActions.Invoking(() => XmlSerializer.Deserialize<Dictionary<string, TierBook>>("<DictionaryOfStringTierBook><d kind=\"dvd\"><Title>t</Title></d></DictionaryOfStringTierBook>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    "The element identifies the type 'CloudNimble.XmlEssentials.Tests.POCOs.TierDvd', which is not a 'CloudNimble.XmlEssentials.Tests.POCOs.TierBook'. Path: /DictionaryOfStringTierBook/d | LineNumber: 1 | BytePositionInLine: 43.");
        }

        [TestMethod]
        public void PolymorphicKeys_HaveTheDiscriminatorOnTheKeyElement()
        {
            var xml = XmlSerializer.Serialize(new Dictionary<KindProduct, int> { [new KindBook { Title = "t", Author = "a" }] = 1, [new KindProduct { Title = "p" }] = 2 }, Bare);
            xml.Should().Be("<DictionaryOfKindProductInt32><Key kind=\"book\"><Title>t</Title><Author>a</Author></Key><Value>1</Value><Key><Title>p</Title></Key><Value>2</Value></DictionaryOfKindProductInt32>");
            var read = XmlSerializer.Deserialize<Dictionary<KindProduct, int>>(xml, Bare)!;
            Describe(read).Should().Be("{KindBook(t,a)=1,KindProduct(p)=2}");
            XmlSerializer.Serialize(read, Bare).Should().Be(xml);
        }

        [TestMethod]
        public void DerivedType_ThatHoldsADictionaryOfItsBaseType_IsBoundAndRoundTrips()
        {
            // Options of their own, so the dictionary is the first type bound and its value type is bound from it.
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var leaf = new KindNode { Label = "leaf" };
            var inner = new KindBranch { Label = "inner", Parts = { ["leaf"] = leaf } };
            RoundTrip(
                new Dictionary<string, KindNode?> { ["root"] = new KindBranch { Label = "root", Parts = { ["inner"] = inner, ["none"] = null } } },
                "<DictionaryOfStringKindNode><root kind=\"branch\"><Label>root</Label><Parts><inner kind=\"branch\"><Label>inner</Label><Parts><leaf><Label>leaf</Label></leaf></Parts></inner><none" + Nil + "/></Parts></root></DictionaryOfStringKindNode>",
                "{root=KindBranch(root,{inner=KindBranch(inner,{leaf=KindNode(leaf)}),none=null})}",
                options);
        }

        [TestMethod]
        public void DerivedValue_ThatClosesACycle_IsNil_WithNoDiscriminator_AsAnItemOfACollectionIs()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, ReferenceHandler = XmlReferenceHandler.IgnoreCycles };
            var branch = new KindBranch { Label = "r" };
            branch.Parts["self"] = branch;
            branch.Parts["other"] = new KindBranch { Label = "o" };
            XmlSerializer.Serialize<KindNode>(branch, options).Should().Be(
                "<KindNode kind=\"branch\"><Label>r</Label><Parts><self" + Nil + "/><other kind=\"branch\"><Label>o</Label><Parts/></other></Parts></KindNode>");
        }

        [TestMethod]
        public async Task DerivedValues_ReadFromAStream_AreTheSame_WhereverTheStreamIsCut()
        {
            const string directory = "<ProductDirectory><Kinds><k kind=\"book\"><Title>b</Title><Author>a</Author></k><n" + Nil + "/></Kinds>"
                + "<Numbered><Key>1</Key><Value><Title>p1</Title></Value><Key>2</Key><Book><Title>b2</Title></Book></Numbered>"
                + "<Products><Key>p</Key><Dvd><Title>d</Title><Runtime>5</Runtime></Dvd></Products>"
                + "<Shapes><s kind=\"square\"><Label>sq</Label><Side>2</Side></s></Shapes></ProductDirectory>";
            var expected = DescribeDirectory(XmlSerializer.Deserialize<ProductDirectory>(directory, Bare)!);
            expected.Should().Be("Kinds=Dictionary`2{k=KindBook(b,a),n=null};Numbered=SortedDictionary`2{1=Product(p1),2=Book(b2,)};Products=Dictionary`2{p=Dvd(d,5)};Shapes={s=KindSquare(sq,2)};Typed=null;Views=null");
            var utf8 = Encoding.UTF8.GetBytes("<ArrayOfProductDirectory>" + directory + directory + "</ArrayOfProductDirectory>");
            var map = Encoding.UTF8.GetBytes("<DictionaryOfStringKindProduct><a kind=\"dvd\"><Title>d</Title><Runtime>4</Runtime></a><b><Title>p</Title></b></DictionaryOfStringKindProduct>");
            for (var chunk = 1; chunk <= utf8.Length; chunk += chunk < 32 ? 1 : 41)
            {
                var options = new XmlSerializerOptions { DefaultBufferSize = 16 };
                var values = new List<string>();
                await foreach (var value in XmlSerializer.DeserializeAsyncEnumerable<ProductDirectory>(new TrickleStream(utf8, chunk), options))
                {
                    values.Add(DescribeDirectory(value!));
                }

                values.Should().Equal([expected, expected], "the stream gives {0} bytes at a time", chunk);
                Describe(await XmlSerializer.DeserializeAsync<Dictionary<string, KindProduct>>(new TrickleStream(map, chunk), options))
                    .Should().Be("{a=KindDvd(d,4),b=KindProduct(p)}", "the stream gives {0} bytes at a time", chunk);
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Describes a value: its runtime type and its members, and the entries of a dictionary in their order.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The description.</returns>
        private static string Describe(object? value)
        {
            return value switch
            {
                null => "null",
                KindBook book => $"KindBook({book.Title},{book.Author})",
                KindDvd dvd => $"KindDvd({dvd.Title},{dvd.Runtime})",
                KindProduct product => $"{product.GetType().Name}({product.Title})",
                Book book => $"Book({book.Title},{book.Author})",
                Dvd dvd => $"Dvd({dvd.Title},{dvd.Runtime})",
                Product product => $"{product.GetType().Name}({product.Title})",
                XsiBook book => $"XsiBook({book.Title},{book.Author})",
                XsiDvd dvd => $"XsiDvd({dvd.Title},{dvd.Runtime})",
                XsiProduct product => $"{product.GetType().Name}({product.Title})",
                FallbackBook book => $"FallbackBook({book.Title},{book.Author})",
                FallbackProduct product => $"{product.GetType().Name}({product.Title})",
                TierAudioBook audio => $"TierAudioBook({audio.Title},{audio.Author},{audio.Minutes})",
                TierBook book => $"{book.GetType().Name}({book.Title},{book.Author})",
                KindCircle circle => $"KindCircle({circle.Label},{circle.Radius})",
                KindSquare square => $"KindSquare({square.Label},{square.Side})",
                KindBranch branch => $"KindBranch({branch.Label},{Describe(branch.Parts)})",
                KindNode node => $"{node.GetType().Name}({node.Label})",
                System.Collections.IDictionary map => DescribeEntries(map),
                _ => value.ToString()!,
            };
        }

        /// <summary>
        /// Describes the entries of a dictionary in the order it gives them.
        /// </summary>
        /// <param name="map">The dictionary.</param>
        /// <returns><c>{key=value,...}</c>.</returns>
        private static string DescribeEntries(System.Collections.IDictionary map)
        {
            var entries = new List<string>();
            foreach (System.Collections.DictionaryEntry entry in map)
            {
                entries.Add(Describe(entry.Key) + "=" + Describe(entry.Value));
            }

            return "{" + string.Join(",", entries) + "}";
        }

        /// <summary>
        /// Describes every member of a <see cref="ProductDirectory"/>, with the type of each dictionary it holds
        /// that is declared as an interface.
        /// </summary>
        /// <param name="value">The directory.</param>
        /// <returns>The description.</returns>
        /// <remarks>
        /// A frozen dictionary is one of several types the runtime picks for its keys, so its type is not named.
        /// </remarks>
        private static string DescribeDirectory(ProductDirectory value)
        {
            static string Of(object? map)
            {
                return map is null ? "null" : map.GetType().Name + Describe(map);
            }

            return $"Kinds={Of(value.Kinds)};Numbered={Of(value.Numbered)};Products={Of(value.Products)};Shapes={(value.Shapes is null ? "null" : Describe(value.Shapes))};Typed={Of(value.Typed)};Views={Of(value.Views)}";
        }

        /// <summary>
        /// Writes a value, reads the document back, and writes what was read.
        /// </summary>
        /// <typeparam name="T">The declared type.</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="expected">The whole document.</param>
        /// <param name="described">What the value read back is, as <see cref="Describe"/> has it.</param>
        /// <param name="options">The options, or null for <see cref="Bare"/>.</param>
        private static void RoundTrip<T>(T value, string expected, string described, XmlSerializerOptions? options = null)
        {
            options ??= Bare;
            var xml = XmlSerializer.Serialize(value, options);
            xml.Should().Be(expected);
            var read = XmlSerializer.Deserialize<T>(xml, options);
            Describe(read).Should().Be(described);
            XmlSerializer.Serialize(read, options).Should().Be(expected);
        }

        #endregion

    }

}
