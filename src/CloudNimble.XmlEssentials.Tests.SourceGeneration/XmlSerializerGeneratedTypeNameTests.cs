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
                // [XmlRoot] names a type wherever the type names an element, and a type that derives from one inherits it,
                // unless its own [XmlRoot] names nothing.
                + "<Feeds><rss><Id>7</Id></rss></Feeds><Unnamed><Unnamed><Id>8</Id></Unnamed></Unnamed><Plains><Plain><Id>9</Id></Plain></Plains>"
                + "<FeedLists><ArrayOfRss><rss><Id>10</Id></rss></ArrayOfRss></FeedLists><Entries><rss><Id>11</Id></rss></Entries><Shadows><Shadow><Id>13</Id></Shadow></Shadows>"
                + "<Maps><DictionaryOfStringInt32><k>12</k></DictionaryOfStringInt32></Maps></Shapes>\n"
                + "fast path: same\nreflection: same\n"
                + "[AQI=]|[8]|[Green]|[[1,2]]|[[3]]|[[h]]|[box 4]|[box [5]]|[box n]|[inner 6]|[feed 7]|[unnamed 8]|[plain 9]|[[feed 10]]|[entry 11]|[shadow 13]|[[k=12]]\n"
                + "[AQI=]|[8]|[Green]|[[1,2]]|[[3]]|[[h]]|[box 4]|[box [5]]|[box n]|[inner 6]|[feed 7]|[unnamed 8]|[plain 9]|[[feed 10]]|[entry 11]|[shadow 13]|[[k=12]]");
        }

        #endregion

    }

}
