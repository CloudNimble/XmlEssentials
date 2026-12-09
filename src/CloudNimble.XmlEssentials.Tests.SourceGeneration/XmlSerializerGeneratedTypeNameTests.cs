using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The write fast path names each item of a wrapped collection after the XML name of the item type, which the
    /// generator works out from the type symbol. It must be the name the runtime library works out from the
    /// <see cref="System.Type"/>, which the reflection resolver writes and every reader expects. Each test compiles a
    /// program with the generator and runs it.
    /// </summary>
    [TestClass]
    public class XmlSerializerGeneratedTypeNameTests
    {

        #region Fields

        private const string Types = """
            public enum Color
            {
                Red,
                Green,
            }

            public sealed class Box<T>
            {
                public T? Value { get; set; }
            }

            public sealed class Outer<T>
            {
                public sealed class Inner
                {
                    public T? Value { get; set; }
                }
            }

            [XmlRoot("rss")]
            public class Feed
            {
                public int Id { get; set; }
            }

            [XmlRoot(Namespace = "urn:unnamed")]
            public sealed class Unnamed
            {
                public int Id { get; set; }
            }

            public sealed class Entry : Feed
            {
            }

            [XmlRoot(Namespace = "urn:shadow")]
            public sealed class Shadow : Feed
            {
            }

            public sealed class Plain
            {
                public int Id { get; set; }
            }

            public sealed class Scalars
            {
                [XmlArray] public List<bool>? Booleans { get; set; }
                [XmlArray] public List<byte>? Bytes { get; set; }
                [XmlArray] public List<sbyte>? SBytes { get; set; }
                [XmlArray] public List<short>? Shorts { get; set; }
                [XmlArray] public List<ushort>? UShorts { get; set; }
                [XmlArray] public List<int>? Ints { get; set; }
                [XmlArray] public List<uint>? UInts { get; set; }
                [XmlArray] public List<long>? Longs { get; set; }
                [XmlArray] public List<ulong>? ULongs { get; set; }
                [XmlArray] public List<float>? Floats { get; set; }
                [XmlArray] public List<double>? Doubles { get; set; }
                [XmlArray] public List<decimal>? Decimals { get; set; }
                [XmlArray] public List<string>? Strings { get; set; }
                [XmlArray] public List<char>? Chars { get; set; }
                [XmlArray] public List<DateTime>? DateTimes { get; set; }
                [XmlArray] public List<DateTimeOffset>? Offsets { get; set; }
                [XmlArray] public List<DateOnly>? Dates { get; set; }
                [XmlArray] public List<TimeOnly>? Times { get; set; }
                [XmlArray] public List<TimeSpan>? Durations { get; set; }
                [XmlArray] public List<Guid>? Guids { get; set; }
                [XmlArray] public List<object>? Objects { get; set; }
            }

            public sealed class Shapes
            {
                [XmlArray] public List<byte[]>? Blobs { get; set; }
                [XmlArray] public List<int?>? Maybes { get; set; }
                [XmlArray] public List<Color>? Colors { get; set; }
                [XmlArray] public List<List<int>>? Lists { get; set; }
                [XmlArray] public List<int[]>? Arrays { get; set; }
                [XmlArray] public List<HashSet<string>>? Sets { get; set; }
                [XmlArray] public List<Box<int>>? Boxes { get; set; }
                [XmlArray] public List<Box<int[]>>? ArrayBoxes { get; set; }
                [XmlArray] public List<Box<Box<string>>>? NestedBoxes { get; set; }
                [XmlArray] public List<Outer<int>.Inner>? Inners { get; set; }
                [XmlArray] public List<Feed>? Feeds { get; set; }
                [XmlArray] public List<Unnamed>? Unnamed { get; set; }
                [XmlArray] public List<Plain>? Plains { get; set; }
                [XmlArray] public List<List<Feed>>? FeedLists { get; set; }
                [XmlArray] public List<Entry>? Entries { get; set; }
                [XmlArray] public List<Shadow>? Shadows { get; set; }
                [XmlArray] public List<Dictionary<string, int>>? Maps { get; set; }
            }

            [XmlSerializable<Scalars>]
            [XmlSerializable<Shapes>]
            internal partial class AppXmlContext : XmlSerializerContext
            {
            }

            [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
            [XmlSerializable<Scalars>]
            [XmlSerializable<Shapes>]
            internal partial class FastXmlContext : XmlSerializerContext
            {
            }

            public static class Show
            {
                public static string F(object? value) => value switch
                {
                    null => "null",
                    string text => text,
                    DateTime time => time.ToString("O", CultureInfo.InvariantCulture),
                    DateTimeOffset or DateOnly or TimeOnly => ((IFormattable)value).ToString("O", CultureInfo.InvariantCulture),
                    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                    byte[] bytes => Convert.ToBase64String(bytes),
                    Entry entry => "entry " + entry.Id,
                    Shadow shadow => "shadow " + shadow.Id,
                    Feed feed => "feed " + feed.Id,
                    KeyValuePair<string, int> pair => pair.Key + "=" + pair.Value,
                    Unnamed unnamed => "unnamed " + unnamed.Id,
                    Plain plain => "plain " + plain.Id,
                    Box<int> box => "box " + box.Value,
                    Box<int[]> box => "box " + L(box.Value),
                    Box<Box<string>> box => "box " + F(box.Value?.Value),
                    Outer<int>.Inner inner => "inner " + inner.Value,
                    System.Collections.IEnumerable items => L(items),
                    _ => value.GetType().Name + " " + value,
                };

                public static string L(System.Collections.IEnumerable? items) => items is null ? "null" : "[" + string.Join(",", items.Cast<object?>().Select(F)) + "]";
            }

            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void ItemOfABuiltInType_IsNamedForItsSchemaType()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    public static string Run()
                    {
                        var value = new Scalars
                        {
                            Booleans = [true], Bytes = [1], SBytes = [-1], Shorts = [-2], UShorts = [3], Ints = [-4], UInts = [5], Longs = [-6], ULongs = [7],
                            Floats = [0.5f], Doubles = [0.25], Decimals = [1.5m], Strings = ["s"], Chars = ['c'],
                            DateTimes = [new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc)], Offsets = [new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.FromHours(2))],
                            Dates = [new DateOnly(2026, 3, 14)], Times = [new TimeOnly(9, 30)], Durations = [TimeSpan.FromMinutes(90)],
                            Guids = [new Guid("0f8fad5b-d9cb-469f-a165-70867728950e")], Objects = ["o"],
                        };
                        return Both.Write(value, new AppXmlContext(Plain()).Scalars, new FastXmlContext(Plain()).Scalars, Plain(), s => string.Join("|",
                            Show.L(s.Booleans), Show.L(s.Bytes), Show.L(s.SBytes), Show.L(s.Shorts), Show.L(s.UShorts), Show.L(s.Ints), Show.L(s.UInts), Show.L(s.Longs), Show.L(s.ULongs),
                            Show.L(s.Floats), Show.L(s.Doubles), Show.L(s.Decimals), Show.L(s.Strings), Show.L(s.Chars), Show.L(s.DateTimes), Show.L(s.Offsets), Show.L(s.Dates),
                            Show.L(s.Times), Show.L(s.Durations), Show.L(s.Guids), Show.L(s.Objects)));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(
                "<Scalars><Booleans><boolean>true</boolean></Booleans><Bytes><unsignedByte>1</unsignedByte></Bytes><SBytes><byte>-1</byte></SBytes><Shorts><short>-2</short></Shorts>"
                + "<UShorts><unsignedShort>3</unsignedShort></UShorts><Ints><int>-4</int></Ints><UInts><unsignedInt>5</unsignedInt></UInts><Longs><long>-6</long></Longs>"
                + "<ULongs><unsignedLong>7</unsignedLong></ULongs><Floats><float>0.5</float></Floats><Doubles><double>0.25</double></Doubles><Decimals><decimal>1.5</decimal></Decimals>"
                + "<Strings><string>s</string></Strings><Chars><char>c</char></Chars><DateTimes><dateTime>2026-03-14T09:30:00Z</dateTime></DateTimes>"
                + "<Offsets><dateTimeOffset>2026-03-14T09:30:00+02:00</dateTimeOffset></Offsets><Dates><dateOnly>2026-03-14</dateOnly></Dates><Times><timeOnly>09:30:00</timeOnly></Times>"
                // TimeSpan has no schema name in either set of rules, so it keeps its CLR name.
                + "<Durations><TimeSpan>PT1H30M</TimeSpan></Durations><Guids><guid>0f8fad5b-d9cb-469f-a165-70867728950e</guid></Guids><Objects><anyType>o</anyType></Objects></Scalars>\n"
                + "fast path: same\nreflection: same\n"
                // An item of type object is read back as the element it is, by both resolvers.
                + "[Boolean True]|[1]|[-1]|[-2]|[3]|[-4]|[5]|[-6]|[7]|[0.5]|[0.25]|[1.5]|[s]|[c]|[2026-03-14T09:30:00.0000000Z]|[2026-03-14T09:30:00.0000000+02:00]|[2026-03-14]"
                + "|[09:30:00.0000000]|[01:30:00]|[0f8fad5b-d9cb-469f-a165-70867728950e]|[XmlElement CloudNimble.Text.Xml.XmlElement]\n"
                + "[Boolean True]|[1]|[-1]|[-2]|[3]|[-4]|[5]|[-6]|[7]|[0.5]|[0.25]|[1.5]|[s]|[c]|[2026-03-14T09:30:00.0000000Z]|[2026-03-14T09:30:00.0000000+02:00]|[2026-03-14]"
                + "|[09:30:00.0000000]|[01:30:00]|[0f8fad5b-d9cb-469f-a165-70867728950e]|[XmlElement CloudNimble.Text.Xml.XmlElement]");
        }

        [TestMethod]
        public void ItemOfACollectionGenericOrNamedType_IsNamedAsTheRuntimeLibraryNamesIt()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    public static string Run()
                    {
                        var value = new Shapes
                        {
                            Blobs = [[1, 2]], Maybes = [8], Colors = [Color.Green], Lists = [[1, 2]], Arrays = [[3]], Sets = [["h"]],
                            Boxes = [new Box<int> { Value = 4 }], ArrayBoxes = [new Box<int[]> { Value = [5] }], NestedBoxes = [new Box<Box<string>> { Value = new Box<string> { Value = "n" } }],
                            Inners = [new Outer<int>.Inner { Value = 6 }], Feeds = [new Feed { Id = 7 }], Unnamed = [new Unnamed { Id = 8 }], Plains = [new Plain { Id = 9 }],
                            FeedLists = [[new Feed { Id = 10 }]], Entries = [new Entry { Id = 11 }], Shadows = [new Shadow { Id = 13 }], Maps = [new Dictionary<string, int> { ["k"] = 12 }],
                        };
                        return Both.Write(value, new AppXmlContext(Plain()).Shapes, new FastXmlContext(Plain()).Shapes, Plain(), s => string.Join("|",
                            Show.L(s.Blobs), Show.L(s.Maybes), Show.L(s.Colors), Show.L(s.Lists), Show.L(s.Arrays), Show.L(s.Sets), Show.L(s.Boxes), Show.L(s.ArrayBoxes),
                            Show.L(s.NestedBoxes), Show.L(s.Inners), Show.L(s.Feeds), Show.L(s.Unnamed), Show.L(s.Plains), Show.L(s.FeedLists), Show.L(s.Entries), Show.L(s.Shadows), Show.L(s.Maps)));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(
                "<Shapes><Blobs><base64Binary>AQI=</base64Binary></Blobs><Maybes><int>8</int></Maybes><Colors><Color>Green</Color></Colors>"
                // A collection is ArrayOf and its item name with a capital, whatever the collection type is.
                + "<Lists><ArrayOfInt><int>1</int><int>2</int></ArrayOfInt></Lists><Arrays><ArrayOfInt><int>3</int></ArrayOfInt></Arrays><Sets><ArrayOfString><string>h</string></ArrayOfString></Sets>"
                // A generic type is its name, Of, and the CLR names of its type arguments, those of a containing type first.
                + "<Boxes><BoxOfInt32><Value>4</Value></BoxOfInt32></Boxes><ArrayBoxes><BoxOfArrayOfInt32><Value>5</Value></BoxOfArrayOfInt32></ArrayBoxes>"
                + "<NestedBoxes><BoxOfBoxOfString><Value><Value>n</Value></Value></BoxOfBoxOfString></NestedBoxes><Inners><InnerOfInt32><Value>6</Value></InnerOfInt32></Inners>"
                // [XmlRoot] names a type wherever the type names an element, and names only that type: one that derives
                // from it is named for itself, as System.Xml.Serialization names it.
                + "<Feeds><rss><Id>7</Id></rss></Feeds><Unnamed><Unnamed><Id>8</Id></Unnamed></Unnamed><Plains><Plain><Id>9</Id></Plain></Plains>"
                + "<FeedLists><ArrayOfRss><rss><Id>10</Id></rss></ArrayOfRss></FeedLists><Entries><Entry><Id>11</Id></Entry></Entries><Shadows><Shadow><Id>13</Id></Shadow></Shadows>"
                + "<Maps><DictionaryOfStringInt32><k>12</k></DictionaryOfStringInt32></Maps></Shapes>\n"
                + "fast path: same\nreflection: same\n"
                + "[AQI=]|[8]|[Green]|[[1,2]]|[[3]]|[[h]]|[box 4]|[box [5]]|[box n]|[inner 6]|[feed 7]|[unnamed 8]|[plain 9]|[[feed 10]]|[entry 11]|[shadow 13]|[[k=12]]\n"
                + "[AQI=]|[8]|[Green]|[[1,2]]|[[3]]|[[h]]|[box 4]|[box [5]]|[box n]|[inner 6]|[feed 7]|[unnamed 8]|[plain 9]|[[feed 10]]|[entry 11]|[shadow 13]|[[k=12]]");
        }

        [TestMethod]
        public void TypeDerivedFromOneInANamespace_TakesItWithInheritNamespace_AsTheReflectionResolverDoes()
        {
            // The namespace is resolved when the type info is created, under the options that ask for it, so a chain
            // that ends in a type with no namespace of its own takes the options' default namespace in both.
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + """
                [XmlRoot("rss", Namespace = "urn:base")]
                [XmlNamespaceDeclaration("b", "urn:base")]
                public class RssBase
                {
                    public string? Title { get; set; }
                }

                [XmlRoot(InheritNamespace = true)]
                public class Feed : RssBase
                {
                    public string? Extra { get; set; }
                }

                [XmlRoot("leaf", InheritNamespace = true)]
                public sealed class Leaf : Feed
                {
                }

                public class Middle : RssBase
                {
                }

                [XmlRoot(InheritNamespace = true)]
                public sealed class MiddleLeaf : Middle
                {
                }

                [XmlRoot("plain")]
                public class PlainBase
                {
                    public string? Title { get; set; }
                }

                [XmlRoot(InheritNamespace = true)]
                public sealed class PlainFeed : PlainBase
                {
                }

                public sealed class Holder
                {
                    public Feed? Feed { get; set; }

                    [XmlArray]
                    public List<Feed> Feeds { get; set; } = [];
                }

                [XmlRoot(Namespace = "urn:own", InheritNamespace = true)]
                public sealed class Both_ : RssBase
                {
                }

                [XmlRoot(InheritNamespace = true)]
                public sealed class Baseless
                {
                    public string? Title { get; set; }
                }

                [XmlSerializable<Feed>]
                [XmlSerializable<Leaf>]
                [XmlSerializable<MiddleLeaf>]
                [XmlSerializable<PlainFeed>]
                [XmlSerializable<List<Feed>>]
                [XmlSerializable<Holder>]
                [XmlSerializable<Both_>]
                [XmlSerializable<Baseless>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
                [XmlSerializable<Feed>]
                [XmlSerializable<Leaf>]
                [XmlSerializable<MiddleLeaf>]
                [XmlSerializable<PlainFeed>]
                [XmlSerializable<List<Feed>>]
                [XmlSerializable<Holder>]
                internal partial class FastXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    private static XmlSerializerOptions Default() => new() { OmitXmlDeclaration = true, DefaultNamespace = "urn:default" };

                    private static string F(RssBase? feed) => feed switch
                    {
                        null => "null",
                        Feed derived => "feed " + derived.Title + " " + derived.Extra,
                        _ => "base " + feed.Title,
                    };

                    public static string Run()
                    {
                        var app = new AppXmlContext(Plain());
                        var fast = new FastXmlContext(Plain());
                        var appDefault = new AppXmlContext(Default());
                        var fastDefault = new FastXmlContext(Default());
                        var holder = new Holder { Feed = new Feed { Title = "f", Extra = "2" }, Feeds = [new Feed { Title = "i", Extra = "3" }] };
                        return string.Join("\n",
                            app.Feed.RootName + " | " + appDefault.Feed.RootName + " | " + app.Leaf.RootName + " | " + appDefault.Leaf.RootName,
                            app.MiddleLeaf.RootName + " | " + appDefault.MiddleLeaf.RootName + " | " + app.PlainFeed.RootName + " | " + appDefault.PlainFeed.RootName,
                            Both.Write(new Feed { Title = "t", Extra = "e" }, app.Feed, fast.Feed, Plain(), F),
                            Both.Write(new Leaf { Title = "t", Extra = "e" }, appDefault.Leaf, fastDefault.Leaf, Default(), F),
                            Both.Write(new MiddleLeaf { Title = "t" }, appDefault.MiddleLeaf, fastDefault.MiddleLeaf, Default(), F),
                            Both.Write(new PlainFeed { Title = "t" }, appDefault.PlainFeed, fastDefault.PlainFeed, Default(), feed => "plain " + feed.Title),
                            Both.Write([new Feed { Title = "a", Extra = "1" }], app.ListFeed, fast.ListFeed, Plain(), items => string.Join(",", items.Select(F))),
                            Both.Write(holder, app.Holder, fast.Holder, Plain(), h => F(h.Feed) + "|" + string.Join(",", h.Feeds.Select(F))),
                            Both.Read("<Feed><Title>t</Title></Feed>", app.Feed, Plain(), F),
                            Both.Try(() => XmlSerializer.Serialize(new Both_(), app.Both_)) + " | " + Both.Try(() => XmlSerializer.Serialize(new Both_(), typeof(Both_), Plain())),
                            Both.Try(() => XmlSerializer.Serialize(new Baseless(), app.Baseless)) + " | " + Both.Try(() => XmlSerializer.Serialize(new Baseless(), typeof(Baseless), Plain())));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(
                "{urn:base}Feed | {urn:base}Feed | {urn:base}leaf | {urn:base}leaf\n"
                + "MiddleLeaf | {urn:default}MiddleLeaf | PlainFeed | {urn:default}PlainFeed\n"
                + "<b:Feed xmlns:b=\"urn:base\"><Title>t</Title><Extra>e</Extra></b:Feed>\nfast path: same\nreflection: same\nfeed t e\nfeed t e\n"
                + "<b:leaf xmlns:b=\"urn:base\"><Title>t</Title><Extra>e</Extra></b:leaf>\nfast path: same\nreflection: same\nfeed t e\nfeed t e\n"
                // The middle type has no attribute, so it and the type that inherits its namespace are in the default
                // namespace; the prefix its base declares, and it inherits, is declared still.
                + "<MiddleLeaf xmlns=\"urn:default\" xmlns:b=\"urn:base\"><Title>t</Title></MiddleLeaf>\nfast path: same\nreflection: same\nbase t\nbase t\n"
                + "<PlainFeed xmlns=\"urn:default\"><Title>t</Title></PlainFeed>\nfast path: same\nreflection: same\nplain t\nplain t\n"
                // An item of a collection that is the document element is in the namespace of its type, and declares it.
                + "<ArrayOfFeed><Feed xmlns=\"urn:base\"><Title>a</Title><Extra>1</Extra></Feed></ArrayOfFeed>\nfast path: same\nreflection: same\nfeed a 1\nfeed a 1\n"
                // A member and the items of a wrapped member are in the namespace their member names.
                + "<Holder><Feed><Title>f</Title><Extra>2</Extra></Feed><Feeds><Feed><Title>i</Title><Extra>3</Extra></Feed></Feeds></Holder>\nfast path: same\nreflection: same\n"
                + "feed f 2|feed i 3\nfeed f 2|feed i 3\n"
                + "XmlException: The root element is not in namespace 'urn:base'. Path: /Feed | LineNumber: 1 | BytePositionInLine: 7.\n"
                + "InvalidOperationException: The type 'Both_' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace."
                + " | InvalidOperationException: The type 'Both_' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace.\n"
                + "InvalidOperationException: The type 'Baseless' sets XmlRootAttribute.InheritNamespace and has no base class. Remove InheritNamespace."
                + " | InvalidOperationException: The type 'Baseless' sets XmlRootAttribute.InheritNamespace and has no base class. Remove InheritNamespace.");
        }

        [TestMethod]
        public void TypeDerivedFromOneNamedByXmlRoot_IsNamedForItself_AsTheReflectionResolverNamesIt()
        {
            // System.Xml.Serialization on .NET 11 names a class with no [XmlRoot] of its own for itself, in no
            // namespace, under a base marked [XmlRoot("rss", Namespace = "urn:base")]: at the root, as a member, as
            // an item, and as a derived type written with xsi:type.
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + """
                [XmlRoot("rss", Namespace = "urn:base")]
                public class RssBase
                {
                    public string? Title { get; set; }
                }

                public class RssFeed : RssBase
                {
                    public string? Extra { get; set; }
                }

                [XmlRoot("gen")]
                public class GenericBase<T>
                {
                    public T? Value { get; set; }
                }

                public sealed class Int32Feed : GenericBase<int>
                {
                }

                [XmlRoot("poly")]
                [XmlPolymorphic(DiscriminatorPlacement = XmlDiscriminatorPlacement.XsiType)]
                [XmlDerivedType<PolyFeed>("PolyFeed")]
                public class PolyBase
                {
                    public string? Title { get; set; }
                }

                public sealed class PolyFeed : PolyBase
                {
                    public string? Extra { get; set; }
                }

                public sealed class Holder
                {
                    public RssFeed? Feed { get; set; }

                    [XmlArray]
                    public List<RssFeed> Feeds { get; set; } = [];
                }

                public sealed class ChoiceHolder
                {
                    [XmlElement<RssBase>]
                    [XmlElement<RssFeed>]
                    public RssBase? Chosen { get; set; }

                    public PolyBase? Poly { get; set; }
                }

                [XmlSerializable<RssFeed>]
                [XmlSerializable<List<RssFeed>>]
                [XmlSerializable<Int32Feed>]
                [XmlSerializable<PolyBase>]
                [XmlSerializable<Holder>]
                [XmlSerializable<ChoiceHolder>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
                [XmlSerializable<RssFeed>]
                [XmlSerializable<List<RssFeed>>]
                [XmlSerializable<Int32Feed>]
                [XmlSerializable<PolyBase>]
                [XmlSerializable<Holder>]
                [XmlSerializable<ChoiceHolder>]
                internal partial class FastXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    private static string F(RssBase? feed) => feed switch
                    {
                        null => "null",
                        RssFeed derived => "feed " + derived.Title + " " + derived.Extra,
                        _ => "base " + feed.Title,
                    };

                    private static string P(PolyBase? poly) => poly switch
                    {
                        null => "null",
                        PolyFeed derived => "poly feed " + derived.Title + " " + derived.Extra,
                        _ => "poly " + poly.Title,
                    };

                    public static string Run()
                    {
                        var app = new AppXmlContext(Plain());
                        var fast = new FastXmlContext(Plain());
                        var holder = new Holder { Feed = new RssFeed { Title = "f", Extra = "2" }, Feeds = [new RssFeed { Title = "i", Extra = "3" }] };
                        var choices = new ChoiceHolder { Chosen = new RssFeed { Title = "c", Extra = "1" }, Poly = new PolyFeed { Title = "p", Extra = "4" } };
                        return string.Join("\n",
                            Both.Write(new RssFeed { Title = "t", Extra = "e" }, app.RssFeed, fast.RssFeed, Plain(), F),
                            Both.Write([new RssFeed { Title = "a", Extra = "1" }], app.ListRssFeed, fast.ListRssFeed, Plain(), items => string.Join(",", items.Select(F))),
                            Both.Write(new Int32Feed { Value = 1 }, app.Int32Feed, fast.Int32Feed, Plain(), feed => "int " + feed.Value),
                            Both.Write<PolyBase>(new PolyFeed { Title = "p", Extra = "x" }, app.PolyBase, fast.PolyBase, Plain(), P),
                            Both.Write(holder, app.Holder, fast.Holder, Plain(), h => F(h.Feed) + "|" + string.Join(",", h.Feeds.Select(F))),
                            Both.Write(choices, app.ChoiceHolder, fast.ChoiceHolder, Plain(), h => F(h.Chosen) + "|" + P(h.Poly)),
                            Both.Read("<rss xmlns=\"urn:base\"><Title>t</Title></rss>", app.RssFeed, Plain(), F));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(
                "<RssFeed><Title>t</Title><Extra>e</Extra></RssFeed>\nfast path: same\nreflection: same\nfeed t e\nfeed t e\n"
                + "<ArrayOfRssFeed><RssFeed><Title>a</Title><Extra>1</Extra></RssFeed></ArrayOfRssFeed>\nfast path: same\nreflection: same\nfeed a 1\nfeed a 1\n"
                + "<Int32Feed><Value>1</Value></Int32Feed>\nfast path: same\nreflection: same\nint 1\nint 1\n"
                + "<poly xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"PolyFeed\"><Title>p</Title><Extra>x</Extra></poly>\nfast path: same\nreflection: same\npoly feed p x\npoly feed p x\n"
                // The write fast path names the items of the wrapped collection itself.
                + "<Holder><Feed><Title>f</Title><Extra>2</Extra></Feed><Feeds><RssFeed><Title>i</Title><Extra>3</Extra></RssFeed></Feeds></Holder>\nfast path: same\nreflection: same\n"
                + "feed f 2|feed i 3\nfeed f 2|feed i 3\n"
                // A choice and a polymorphic member have no write fast path; the context writes them through metadata.
                + "<ChoiceHolder><RssFeed><Title>c</Title><Extra>1</Extra></RssFeed>"
                + "<Poly xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"PolyFeed\"><Title>p</Title><Extra>4</Extra></Poly></ChoiceHolder>\n"
                + "fast path: InvalidOperationException: The type info for 'ChoiceHolder' was generated in XmlSourceGenerationMode.Serialization, which provides no property metadata. "
                + "It can only write a type that has a write fast path, with the options it was compiled for. Use XmlSourceGenerationMode.Default or XmlSourceGenerationMode.Metadata.\n"
                + "reflection: same\nfeed c 1|poly feed p 4\nfeed c 1|poly feed p 4\n"
                // The element of the base, in the namespace of the base, is not the element of the derived type.
                + "XmlException: The root element does not match 'RssFeed'. Path: /RssFeed | LineNumber: 1 | BytePositionInLine: 23.");
        }

        #endregion

    }

}
