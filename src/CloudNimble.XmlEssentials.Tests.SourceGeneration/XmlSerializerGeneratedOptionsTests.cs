using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// A generated context follows the options it runs with, and gives the result the reflection resolver gives
    /// for them. Each test compiles a program with the generator and runs it.
    /// </summary>
    [TestClass]
    public class XmlSerializerGeneratedOptionsTests
    {

        #region Fields

        private const string BclNil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>";

        private const string All =
            "<Parcel><BaseField>1</BaseField><BaseProp>2</BaseProp><Field>3</Field><Count" + BclNil + "<n>4</n><Letter>97</Letter>"
            + "<Named><v>5</v></Named><Plain><int>6</int></Plain><Sent>2026-03-14T09:30:00Z</Sent><Marked" + BclNil + "<t>7</t></Parcel>";

        private const string Note = "<Note" + BclNil;

        private const string Offset = "<Sent>2026-03-14T09:30:00+00:00</Sent><Marked" + BclNil + "<t>7</t></Parcel>";

        private const string Plain = "<Parcel><BaseProp>2</BaseProp><Count" + BclNil + "<n>4</n><Letter>a</Letter>";

        private const string Shown = "3,4,a,5,6,00:00:00,True";

        /// <summary>
        /// What a program that uses closed types declares itself: nothing on .NET 11, whose base library has the
        /// attribute the compiler writes on a closed type, and that attribute on an earlier .NET, which does not.
        /// </summary>
#if NET11_0_OR_GREATER
        private const string ClosedTypes = "";
#else
        private const string ClosedTypes = """

            namespace System.Runtime.CompilerServices
            {
                [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = false)]
                internal sealed class IsClosedTypeAttribute : Attribute
                {
                }
            }

            """;
#endif

        /// <summary>
        /// A closed generic type whose derived types put a constraint on the type arguments they pass to it, a
        /// drawing that holds it closed over arguments that meet some of the constraints and break others, and a
        /// context for the drawing.
        /// </summary>
        private const string ConstrainedClosedTypes = """

            namespace Lib
            {
                public closed class Pick<X, Y>
                {
                }

                public sealed class Valued<A, B> : Pick<A, B> where A : struct
                {
                }

                public sealed class Plain<A, B> : Pick<A, B> where A : unmanaged
                {
                }

                public sealed class Made<A, B> : Pick<A, B> where A : new()
                {
                }

                public sealed class Classy<A, B> : Pick<A, B> where A : class
                {
                }

                public sealed class Sorted<A, B> : Pick<A, B> where A : IComparable<B>
                {
                }

                public sealed class Wider<A, B> : Pick<A, B> where A : B
                {
                }

                public sealed class Shaped<A, B> : Pick<A, B> where A : Shape
                {
                }

                public sealed class Rows<A, B> : Pick<A, B> where A : IEnumerable<B[]>
                {
                }

                public struct Point
                {
                    public string? Name { get; set; }
                }

                public abstract class Shape
                {
                }

                public sealed class Square : Shape
                {
                }

                public sealed class Locked
                {
                    private Locked()
                    {
                    }
                }
            }

            public sealed class Drawing
            {
                [XmlArray]
                public List<Lib.Pick<int, string>> IntText { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<string, int>> TextInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<int, int>> IntInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<string, string>> TextText { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<Lib.Point, int>> PointInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<int[], int>> ArrayInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<Lib.Shape, int>> ShapeInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<Lib.Square, int>> SquareInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<List<int>, int>> ListInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<int?, int>> NullableInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<Lib.Locked, int>> LockedInt { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<string, object>> TextObject { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<object, string>> ObjectText { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<int, object>> IntObject { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<int, long>> IntLong { get; set; } = new();

                [XmlArray]
                public List<Lib.Pick<List<int[]>, int>> RowsInt { get; set; } = new();
            }

            [XmlSerializable<Drawing>]
            internal partial class AppXmlContext : XmlSerializerContext
            {
            }

            """;

        /// <summary>
        /// A closed generic type whose derived types pass their type parameters to it in other orders and shapes.
        /// </summary>
        private const string GenericClosedShapes = """

            namespace Lib
            {
                public closed class Duo<X, Y>
                {
                }

                public sealed class Same<A, B> : Duo<A, B>
                {
                }

                public sealed class Flip<A, B> : Duo<B, A>
                {
                    public A? First { get; set; }
                }

                public sealed class Half<T> : Duo<T, int>
                {
                }

                public sealed class Twin<T> : Duo<T, T>
                {
                }

                public sealed class Wrap<T> : Duo<List<T>, T>
                {
                }

                public sealed class Nest<T> : Duo<List<T>, string>
                {
                }

                public sealed class Grid<T> : Duo<T[], T>
                {
                }

                public closed class Mid<T> : Duo<T, long>
                {
                }

                public sealed class Leaf<T> : Mid<T>
                {
                }

                public sealed class Outer<T>
                {
                    public sealed class Inner : Duo<T, short>
                    {
                    }
                }
            }

            """;

        /// <summary>
        /// Gives the name of a type with its type arguments, as C# writes it.
        /// </summary>
        private const string Names = """

            public static class Names
            {
                public static string Of(Type type)
                {
                    var name = type.Name;
                    var arity = name.IndexOf('`');
                    return arity < 0 && !type.IsGenericType
                        ? name
                        : (arity < 0 ? name : name.Substring(0, arity)) + "<" + string.Join(",", Array.ConvertAll(type.GetGenericArguments(), Of)) + ">";
                }

                public static string Of<T>(IEnumerable<T> items)
                {
                    var names = new List<string>();
                    foreach (var item in items)
                    {
                        names.Add(Of(item!.GetType()));
                    }

                    return "[" + string.Join(" ", names) + "]";
                }
            }

            """;

        private const string Usings = """
            using System;
            using System.Collections.Generic;
            using CloudNimble.Text.Xml;
            using CloudNimble.Text.Xml.Serialization;

            """;

        /// <summary>
        /// Writes a value through the context and through the reflection resolver with options built the same
        /// way, and reads the context's document back through both. A failure is reported as its message.
        /// </summary>
        private const string Compare = """

            public static class Both
            {
                public static string Write<T>(T value, Func<XmlSerializerOptions, XmlTypeInfo<T>> info, Func<T, string> show, Action<XmlSerializerOptions>? configure = null)
                {
                    try
                    {
                        var generatedOptions = new XmlSerializerOptions { OmitXmlDeclaration = true };
                        configure?.Invoke(generatedOptions);
                        var typeInfo = info(generatedOptions);
                        var reflectionOptions = new XmlSerializerOptions { OmitXmlDeclaration = true };
                        configure?.Invoke(reflectionOptions);
                        var generated = XmlSerializer.Serialize(value, typeInfo);
                        var reflected = XmlSerializer.Serialize(value, typeof(T), reflectionOptions);
                        var readByContext = show(XmlSerializer.Deserialize(generated, typeInfo)!);
                        var readByReflection = show((T)XmlSerializer.Deserialize(generated, typeof(T), reflectionOptions)!);
                        return generated + "\n" + (generated == reflected ? "same" : "reflection: " + reflected) + "\n" + readByContext + "\n" + readByReflection;
                    }
                    catch (Exception ex)
                    {
                        return ex.GetType().Name + ": " + ex.Message;
                    }
                }
            }
            """;

        private const string Item = """
            public sealed class Item
            {
                [XmlAttribute]
                public string? Code { get; set; }

                public string? Name { get; set; }

                public int Count { get; set; }

                public int? Limit { get; set; }

                public double Ratio { get; set; }

                [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull)]
                public string? Note { get; set; }

                [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingDefault)]
                public int Rank { get; set; }

                [XmlIgnore(Condition = XmlIgnoreCondition.Never)]
                public string? Always { get; set; }
            }

            [XmlSerializable<Item>]
            internal partial class AppXmlContext : XmlSerializerContext
            {
            }

            """;

        private const string Nil = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";

        #endregion

        #region Public Methods

        [TestMethod]
        public void MemberOrder_IsFollowedByAGeneratedContext_UnderEachSetting_AsTheReflectionResolverFollowsIt()
        {
            // The declarations interleave fields and properties, so declaration order is none of the expected orders.
            // Each class keeps its place (base first), each kind keeps its declaration order, and Lead's explicit
            // order puts it before everything.
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                public class Base
                {
                    public int BaseProp { get; set; }

                    public int BaseField;

                    public int BaseLate { get; set; }
                }

                public sealed class Mixed : Base
                {
                    public int F1;

                    public int P1 { get; set; }

                    public int F2;

                    [XmlPropertyOrder(-1)]
                    public int Lead { get; set; }

                    public int P2 { get; set; }
                }

                [XmlSerializable<Mixed>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                // Seeded with the fields, the default order keeps the write fast path; FieldsFirst leaves it.
                [XmlSourceGenerationOptions(IncludeFields = true, OmitXmlDeclaration = true)]
                [XmlSerializable<Mixed>]
                internal partial class PropertiesFirstXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(IncludeFields = true, MemberOrder = XmlMemberOrder.FieldsFirst, OmitXmlDeclaration = true)]
                [XmlSerializable<Mixed>]
                internal partial class FieldsFirstXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static Mixed Value() => new Mixed { BaseProp = 11, BaseField = 12, BaseLate = 13, F1 = 14, P1 = 15, F2 = 16, Lead = 17, P2 = 18 };

                    private static string Show(Mixed m) => string.Join(",", m.Lead, m.BaseProp, m.BaseField, m.BaseLate, m.P1, m.F1, m.P2, m.F2);

                    public static string Run()
                    {
                        var fast = XmlSerializer.Serialize(Value(), PropertiesFirstXmlContext.Default.Mixed);
                        var fastReflected = XmlSerializer.Serialize(Value(), new XmlSerializerOptions { IncludeFields = true, OmitXmlDeclaration = true });
                        var seeded = XmlSerializer.Serialize(Value(), FieldsFirstXmlContext.Default.Mixed);
                        var reflected = XmlSerializer.Serialize(Value(), new XmlSerializerOptions { IncludeFields = true, MemberOrder = XmlMemberOrder.FieldsFirst, OmitXmlDeclaration = true });
                        return string.Join("\n",
                            Both.Write(Value(), o => new AppXmlContext(o).Mixed, Show, o => o.IncludeFields = true),
                            Both.Write(Value(), o => new AppXmlContext(o).Mixed, Show, o => { o.IncludeFields = true; o.MemberOrder = XmlMemberOrder.FieldsFirst; }),
                            fast == fastReflected ? fast : fast + " <> reflection: " + fastReflected,
                            Show(XmlSerializer.Deserialize(fast, PropertiesFirstXmlContext.Default.Mixed)!),
                            seeded == reflected ? seeded : seeded + " <> reflection: " + reflected,
                            Show(XmlSerializer.Deserialize(seeded, FieldsFirstXmlContext.Default.Mixed)!));
                    }
                }
                """ + Compare).Should().Be(
                "<Mixed><Lead>17</Lead><BaseProp>11</BaseProp><BaseLate>13</BaseLate><BaseField>12</BaseField><P1>15</P1><P2>18</P2><F1>14</F1><F2>16</F2></Mixed>\nsame\n"
                + "17,11,12,13,15,14,18,16\n17,11,12,13,15,14,18,16\n"
                + "<Mixed><Lead>17</Lead><BaseField>12</BaseField><BaseProp>11</BaseProp><BaseLate>13</BaseLate><F1>14</F1><F2>16</F2><P1>15</P1><P2>18</P2></Mixed>\nsame\n"
                + "17,11,12,13,15,14,18,16\n17,11,12,13,15,14,18,16\n"
                + "<Mixed><Lead>17</Lead><BaseProp>11</BaseProp><BaseLate>13</BaseLate><BaseField>12</BaseField><P1>15</P1><P2>18</P2><F1>14</F1><F2>16</F2></Mixed>\n"
                + "17,11,12,13,15,14,18,16\n"
                + "<Mixed><Lead>17</Lead><BaseField>12</BaseField><BaseProp>11</BaseProp><BaseLate>13</BaseLate><F1>14</F1><F2>16</F2><P1>15</P1><P2>18</P2></Mixed>\n"
                + "17,11,12,13,15,14,18,16");
        }

        [TestMethod]
        public void SettingsOfTheBclDefaults_AreFollowedByAGeneratedContext_AsTheReflectionResolverFollowsThem()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                public class ParcelBase
                {
                    public int BaseField = 1;

                    public int BaseProp { get; set; } = 2;
                }

                public sealed class Parcel : ParcelBase
                {
                    public int Field = 3;

                    public int? Count { get; set; }

                    [XmlElement("n")]
                    public List<int> Flat { get; set; } = new() { 4 };

                    public char Letter { get; set; } = 'a';

                    [XmlArrayItem("v")]
                    public List<int> Named { get; set; } = new() { 5 };

                    public string? Note { get; set; }

                    public List<int> Plain { get; set; } = new() { 6 };

                    public DateTimeOffset Sent { get; set; } = new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);

                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNullReference)]
                    public int? Marked { get; set; }

                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNullReference)]
                    public string? MarkedText { get; set; }

                    [XmlElement<int>("t")]
                    public List<int> Typed { get; set; } = new() { 7 };
                }

                [XmlSerializable<Parcel>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                // This seed leaves the write fast path in use, so the fast path is what writes the wrappers.
                [XmlSourceGenerationOptions(DefaultCollectionMapping = XmlCollectionMapping.Wrapped, OmitXmlDeclaration = true)]
                [XmlSerializable<Parcel>]
                internal partial class WrappedXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(
                    CharHandling = XmlCharHandling.Number,
                    DefaultCollectionMapping = XmlCollectionMapping.Wrapped,
                    DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNullReference,
                    IncludeFields = true,
                    MemberOrder = XmlMemberOrder.FieldsFirst,
                    OmitXmlDeclaration = true,
                    UtcOffsetHandling = XmlUtcOffsetHandling.WriteZ)]
                [XmlSerializable<Parcel>]
                internal partial class SeededXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Show(Parcel parcel) => parcel.Field + "," + parcel.Flat[0] + "," + parcel.Letter + "," + parcel.Named[0] + "," + parcel.Plain[0] + "," + parcel.Sent.Offset + "," + (parcel.Count is null);

                    private static void All(XmlSerializerOptions options)
                    {
                        options.CharHandling = XmlCharHandling.Number;
                        options.DefaultCollectionMapping = XmlCollectionMapping.Wrapped;
                        options.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNullReference;
                        options.IncludeFields = true;
                        options.MemberOrder = XmlMemberOrder.FieldsFirst;
                        options.UtcOffsetHandling = XmlUtcOffsetHandling.WriteZ;
                    }

                    public static string Run()
                    {
                        var seeded = SeededXmlContext.Default.Options;
                        var same = new XmlSerializerOptions { OmitXmlDeclaration = true };
                        All(same);
                        var fromSeed = XmlSerializer.Serialize(new Parcel(), SeededXmlContext.Default.Parcel);
                        var fromReflection = XmlSerializer.Serialize(new Parcel(), same);
                        var fast = XmlSerializer.Serialize(new Parcel(), WrappedXmlContext.Default.Parcel);
                        var slow = XmlSerializer.Serialize(new Parcel(), new XmlSerializerOptions { DefaultCollectionMapping = XmlCollectionMapping.Wrapped, OmitXmlDeclaration = true });

                        return string.Join("\n",
                            Both.Write(new Parcel(), o => new AppXmlContext(o).Parcel, Show),
                            Both.Write(new Parcel(), o => new AppXmlContext(o).Parcel, Show, o => o.DefaultCollectionMapping = XmlCollectionMapping.Wrapped),
                            Both.Write(new Parcel(), o => new AppXmlContext(o).Parcel, Show, All),
                            seeded.CharHandling + "," + seeded.DefaultCollectionMapping + "," + seeded.DefaultIgnoreCondition + "," + seeded.MemberOrder + "," + seeded.UtcOffsetHandling,
                            fromSeed == fromReflection ? fromSeed : fromSeed + " <> reflection: " + fromReflection,
                            fast == slow ? fast : fast + " <> reflection: " + slow);
                    }
                }
                """ + Compare).Should().Be(
                Plain + "<Named>5</Named>" + Note + "<Plain>6</Plain>" + Offset + "\nsame\n" + Shown + "\n" + Shown + "\n"
                + Plain + "<Named><v>5</v></Named>" + Note + "<Plain><int>6</int></Plain>" + Offset + "\nsame\n" + Shown + "\n" + Shown + "\n"
                + All + "\nsame\n" + Shown + "\n" + Shown + "\n"
                + "Number,Wrapped,WhenWritingNullReference,FieldsFirst,WriteZ\n"
                + All + "\n"
                + Plain + "<Named><v>5</v></Named>" + Note + "<Plain><int>6</int></Plain>" + Offset);
        }

        [TestMethod]
        public void Options_TheFastPathWasNotCompiledFor_AreAppliedFromTheMetadata()
        {
            const string Plain = "<Item><Name " + Nil + "/><Count>0</Count><Limit " + Nil + "/><Ratio>0</Ratio><Always " + Nil + "/></Item>";
            // The write fast path has the names and the choice of members compiled in. With other options it is not
            // used, and the document is written from the metadata, as the reflection resolver writes it.
            XmlSerializerGeneratorTests.RunGenerated(Usings + Item + """
                public static class Use
                {
                    public static string Run()
                    {
                        static string Show(Item item) => item.Name ?? "null";
                        return string.Join("\n",
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.PropertyNamingPolicy = XmlNamingPolicy.CamelCase),
                            Both.Write(new Item { Code = "c" }, o => new AppXmlContext(o).Item, Show, o => o.AttributeNamingPolicy = XmlNamingPolicy.KebabCaseUpper),
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.DefaultPropertyMapping = XmlPropertyMapping.Attribute),
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.IncludeFields = true),
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.IgnoreReadOnlyProperties = true),
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.IgnoreReadOnlyFields = true),
                            Both.Write(new Item { Name = "n" }, o => new AppXmlContext(o).Item, Show, o => o.Converters.Add(new Upper())),
                            Both.Write(new Item(), o => new AppXmlContext(o).Item, Show, o => o.Converters.Add(new Whole())));
                    }
                }

                public sealed class Upper : XmlConverter<string>
                {
                    public override string? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
                    {
                        string? value = null;
                        while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
                        {
                            value = reader.GetString();
                        }

                        return value;
                    }

                    public override void Write(Utf8XmlWriter writer, string value, XmlSerializerOptions options) => writer.WriteStringValue(value.ToUpperInvariant());
                }

                public sealed class Whole : XmlConverter<Item>
                {
                    public override Item? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
                    {
                        while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
                        {
                        }

                        return new Item { Name = "whole" };
                    }

                    public override void Write(Utf8XmlWriter writer, Item value, XmlSerializerOptions options) => writer.WriteStringValue("item");
                }
                """ + Compare).Should().Be(string.Join("\n",
                "<item><name " + Nil + "/><count>0</count><limit " + Nil + "/><ratio>0</ratio><always " + Nil + "/></item>", "same", "null", "null",
                "<Item CODE=\"c\"><Name " + Nil + "/><Count>0</Count><Limit " + Nil + "/><Ratio>0</Ratio><Always " + Nil + "/></Item>", "same", "null", "null",
                "<Item Count=\"0\" Ratio=\"0\"/>", "same", "null", "null",
                Plain, "same", "null", "null",
                Plain, "same", "null", "null",
                Plain, "same", "null", "null",
                "<Item><Name>N</Name><Count>0</Count><Limit " + Nil + "/><Ratio>0</Ratio><Always " + Nil + "/></Item>", "same", "N", "N",
                "<Item>item</Item>", "same", "whole", "whole"));
        }

        [TestMethod]
        public void CompiledSettings_ThatTheSeedSets_AreAccepted()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                public sealed class Item
                {
                    public string? FirstName { get; set; }

                    public int ItemCount;

                    public string? Note { get; set; }
                }

                [XmlSourceGenerationOptions(
                    OmitXmlDeclaration = true,
                    PropertyNamingPolicy = XmlKnownNamingPolicy.CamelCase,
                    AttributeNamingPolicy = XmlKnownNamingPolicy.KebabCaseLower,
                    DefaultPropertyMapping = XmlPropertyMapping.Attribute,
                    IncludeFields = true,
                    DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull)]
                [XmlSerializable<Item>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    public static string Run()
                    {
                        var seeded = XmlSerializer.Serialize(new Item { FirstName = "Ada", ItemCount = 2 }, AppXmlContext.Default.Item);
                        var same = new XmlSerializerOptions
                        {
                            OmitXmlDeclaration = true,
                            PropertyNamingPolicy = XmlNamingPolicy.CamelCase,
                            AttributeNamingPolicy = XmlNamingPolicy.KebabCaseLower,
                            DefaultPropertyMapping = XmlPropertyMapping.Attribute,
                            IncludeFields = true,
                            DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
                        };
                        var given = XmlSerializer.Serialize(new Item { FirstName = "Ada", ItemCount = 2 }, new AppXmlContext(same).Item);
                        var reflected = XmlSerializer.Serialize(new Item { FirstName = "Ada", ItemCount = 2 }, typeof(Item), new XmlSerializerOptions
                        {
                            OmitXmlDeclaration = true,
                            PropertyNamingPolicy = XmlNamingPolicy.CamelCase,
                            AttributeNamingPolicy = XmlNamingPolicy.KebabCaseLower,
                            DefaultPropertyMapping = XmlPropertyMapping.Attribute,
                            IncludeFields = true,
                            DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
                        });
                        return seeded + "\n" + given + "\n" + reflected + "\n" + AppXmlContext.Default.Options.DefaultIgnoreCondition + "," + AppXmlContext.Default.Options.DefaultPropertyMapping;
                    }
                }
                """).Should().Be(
                "<item first-name=\"Ada\" item-count=\"2\"/>\n<item first-name=\"Ada\" item-count=\"2\"/>\n<item first-name=\"Ada\" item-count=\"2\"/>\nWhenWritingNull,Attribute");
        }

        [TestMethod]
        public void ElementNamingPolicy_OnTheContext_NamesElements_InPlaceOfThePropertyPolicy()
        {
            // An element naming policy takes precedence over the property naming policy for elements, as the options do.
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                public sealed class Item
                {
                    public string? FirstName { get; set; }

                    public int ItemCount { get; set; }
                }

                [XmlSourceGenerationOptions(
                    OmitXmlDeclaration = true,
                    PropertyNamingPolicy = XmlKnownNamingPolicy.CamelCase,
                    ElementNamingPolicy = XmlKnownNamingPolicy.SnakeCaseLower)]
                [XmlSerializable<Item>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    public static string Run()
                    {
                        var seeded = XmlSerializer.Serialize(new Item { FirstName = "Ada", ItemCount = 2 }, AppXmlContext.Default.Item);
                        var reflected = XmlSerializer.Serialize(new Item { FirstName = "Ada", ItemCount = 2 }, typeof(Item), new XmlSerializerOptions
                        {
                            OmitXmlDeclaration = true,
                            PropertyNamingPolicy = XmlNamingPolicy.CamelCase,
                            ElementNamingPolicy = XmlNamingPolicy.SnakeCaseLower,
                        });
                        return seeded + "\n" + reflected;
                    }
                }
                """).Should().Be(
                "<item><first_name>Ada</first_name><item_count>2</item_count></item>\n<item><first_name>Ada</first_name><item_count>2</item_count></item>");
        }

        [TestMethod]
        public void IgnoreConditions_OnMembersAndInOptions_AreFollowed()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + Item + """
                public static class Use
                {
                    public static string Run()
                    {
                        static string Show(Item item) => item.Count + "," + (item.Limit?.ToString() ?? "null") + "," + item.Rank;
                        return string.Join("\n",
                            Both.Write(new Item { Ratio = 1 }, o => new AppXmlContext(o).Item, Show),
                            Both.Write(new Item { Ratio = 1 }, o => new AppXmlContext(o).Item, Show, o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull),
                            Both.Write(new Item { Ratio = 1 }, o => new AppXmlContext(o).Item, Show, o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingDefault),
                            Both.Write(new Item { Code = "c", Name = "n", Count = 1, Limit = 0, Ratio = 2, Note = "t", Rank = 3, Always = "a" }, o => new AppXmlContext(o).Item, Show, o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingDefault));
                    }
                }
                """ + Compare).Should().Be(
                "<Item><Name " + Nil + "/><Count>0</Count><Limit " + Nil + "/><Ratio>1</Ratio><Always " + Nil + "/></Item>\nsame\n0,null,0\n0,null,0\n" +
                "<Item><Count>0</Count><Ratio>1</Ratio><Always " + Nil + "/></Item>\nsame\n0,null,0\n0,null,0\n" +
                "<Item><Ratio>1</Ratio><Always " + Nil + "/></Item>\nsame\n0,null,0\n0,null,0\n" +
                "<Item Code=\"c\"><Name>n</Name><Count>1</Count><Limit>0</Limit><Ratio>2</Ratio><Note>t</Note><Rank>3</Rank><Always>a</Always></Item>\nsame\n1,0,3\n1,0,3");
        }

        [TestMethod]
        public void IgnoreConditions_ForOneDirection_AreFollowedAsTheReflectionResolverFollowsThem()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class Directions
                {
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public int Count { get; set; } = 1;

                    [XmlElement("Item")]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public List<int> Items { get; set; } = new() { 1 };

                    public string Normal { get; set; } = "n";

                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public string ReadIgnored { get; set; } = "r";

                    [XmlAttribute]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public string ReadIgnoredAttribute { get; set; } = "ra";

                    [XmlArray]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public List<int> Tags { get; set; } = new() { 1 };

                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenWriting)]
                    public string WriteIgnored { get; set; } = "w";

                    [XmlAttribute]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenWriting)]
                    public string WriteIgnoredAttribute { get; set; } = "wa";

                    [XmlArray]
                    public List<int> GetOnly { get; } = new() { 1 };
                }

                public sealed class Plain
                {
                    [XmlAttribute]
                    public string Code { get; set; } = "c";

                    public string? Maybe { get; set; }

                    public string Name { get; set; } = "n";

                    [XmlArray]
                    public List<int> Tags { get; set; } = new() { 1 };
                }

                public sealed class Body
                {
                    [XmlText]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public int Number { get; set; } = 1;
                }

                public sealed record Pair([property: XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] string Name, string Other);

                public sealed class Needs
                {
                    public required string Name { get; set; }
                }

                public sealed class Starts
                {
                    public string Name { get; init; } = "n";
                }

                [XmlSerializable<Directions>]
                [XmlSerializable<Plain>]
                [XmlSerializable<Body>]
                [XmlSerializable<Pair>]
                [XmlSerializable<Needs>]
                [XmlSerializable<Starts>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>";

                    // Runs the same work through a generated context and through the reflection resolver, each with
                    // its own options, and reports one result when they agree.
                    private static string Same(Func<XmlSerializerOptions, string> generated, Func<XmlSerializerOptions, string> reflected, Action<XmlSerializerOptions>? configure = null)
                    {
                        string Run(Func<XmlSerializerOptions, string> work)
                        {
                            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
                            configure?.Invoke(options);
                            try
                            {
                                return work(options);
                            }
                            catch (Exception ex)
                            {
                                return ex.GetType().Name + ": " + ex.Message;
                            }
                        }

                        var fromContext = Run(generated);
                        var fromReflection = Run(reflected);
                        return fromContext == fromReflection ? fromContext : fromContext + " <> reflection: " + fromReflection;
                    }

                    private static string Show(Directions d) => string.Join(",", d.Count, string.Join(";", d.Items), d.Normal, d.ReadIgnored, d.ReadIgnoredAttribute, string.Join(";", d.Tags), d.WriteIgnored, d.WriteIgnoredAttribute, string.Join(";", d.GetOnly));

                    private static string Show(Plain p) => string.Join(",", p.Code, p.Maybe ?? "null", p.Name, string.Join(";", p.Tags));

                    public static string Run()
                    {
                        const string directions =
                            "<Directions ReadIgnoredAttribute=\"x\" WriteIgnoredAttribute=\"x\"><Count>not a number</Count><Item>not a number</Item><Normal>x</Normal>" +
                            "<ReadIgnored>x</ReadIgnored><Tags><int>not a number</int></Tags><WriteIgnored>x</WriteIgnored><GetOnly><int>not a number</int></GetOnly></Directions>";
                        const string plain = "<Plain Code=\"x\"><Maybe>m</Maybe><Name>x</Name><Tags><int>9</int></Tags></Plain>";
                        Action<XmlSerializerOptions> whenReading = o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenReading;
                        Action<XmlSerializerOptions> whenWriting = o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWriting;
                        return string.Join("\n",
                            Same(o => XmlSerializer.Serialize(new Directions(), new AppXmlContext(o).Directions), o => XmlSerializer.Serialize(new Directions(), typeof(Directions), o)),
                            Same(o => Show(XmlSerializer.Deserialize(directions, new AppXmlContext(o).Directions)!), o => Show((Directions)XmlSerializer.Deserialize(directions, typeof(Directions), o)!)),
                            Same(o => Show(XmlSerializer.Deserialize(directions, new AppXmlContext(o).Directions)!), o => Show((Directions)XmlSerializer.Deserialize(directions, typeof(Directions), o)!),
                                o => { o.UnmappedMemberHandling = XmlUnmappedMemberHandling.Disallow; o.RespectNullableAnnotations = true; }),
                            Same(o => XmlSerializer.Serialize(new Directions { WriteIgnored = null!, WriteIgnoredAttribute = null! }, new AppXmlContext(o).Directions),
                                o => XmlSerializer.Serialize(new Directions { WriteIgnored = null!, WriteIgnoredAttribute = null! }, typeof(Directions), o),
                                o => o.RespectNullableAnnotations = true),
                            Same(o => Show(XmlSerializer.Deserialize("<Directions><ReadIgnored" + Nil + "<Tags" + Nil + "</Directions>", new AppXmlContext(o).Directions)!),
                                o => Show((Directions)XmlSerializer.Deserialize("<Directions><ReadIgnored" + Nil + "<Tags" + Nil + "</Directions>", typeof(Directions), o)!),
                                o => o.RespectNullableAnnotations = true),
                            Same(o => XmlSerializer.Serialize(new Plain(), new AppXmlContext(o).Plain), o => XmlSerializer.Serialize(new Plain(), typeof(Plain), o), whenWriting),
                            Same(o => Show(XmlSerializer.Deserialize(plain, new AppXmlContext(o).Plain)!), o => Show((Plain)XmlSerializer.Deserialize(plain, typeof(Plain), o)!), whenWriting),
                            Same(o => XmlSerializer.Serialize(new Plain(), new AppXmlContext(o).Plain), o => XmlSerializer.Serialize(new Plain(), typeof(Plain), o), whenReading),
                            Same(o => Show(XmlSerializer.Deserialize(plain, new AppXmlContext(o).Plain)!), o => Show((Plain)XmlSerializer.Deserialize(plain, typeof(Plain), o)!), whenReading),
                            Same(o => XmlSerializer.Serialize(new Directions(), new AppXmlContext(o).Directions), o => XmlSerializer.Serialize(new Directions(), typeof(Directions), o), whenWriting),
                            Same(o => { var context = new AppXmlContext(o); return XmlSerializer.Serialize(new Body(), context.Body) + XmlSerializer.Deserialize("<Body>not a number</Body>", context.Body)!.Number; },
                                o => XmlSerializer.Serialize(new Body(), typeof(Body), o) + ((Body)XmlSerializer.Deserialize("<Body>not a number</Body>", typeof(Body), o)!).Number),
                            Same(o => XmlSerializer.Deserialize("<Pair><Name>x</Name><Other>y</Other></Pair>", new AppXmlContext(o).Pair)!.ToString(),
                                o => XmlSerializer.Deserialize("<Pair><Name>x</Name><Other>y</Other></Pair>", typeof(Pair), o)!.ToString()!),
                            Same(o => XmlSerializer.Deserialize("<Pair><Name>x</Name><Other>y</Other></Pair>", new AppXmlContext(o).Pair)!.ToString(),
                                o => XmlSerializer.Deserialize("<Pair><Name>x</Name><Other>y</Other></Pair>", typeof(Pair), o)!.ToString()!, whenReading),
                            Same(o => XmlSerializer.Deserialize("<Needs><Name>x</Name></Needs>", new AppXmlContext(o).Needs)!.Name,
                                o => ((Needs)XmlSerializer.Deserialize("<Needs><Name>x</Name></Needs>", typeof(Needs), o)!).Name, whenReading),
                            Same(o => XmlSerializer.Deserialize("<Starts><Name>x</Name></Starts>", new AppXmlContext(o).Starts)!.Name,
                                o => ((Starts)XmlSerializer.Deserialize("<Starts><Name>x</Name></Starts>", typeof(Starts), o)!).Name, whenReading));
                    }
                }
                """).Should().Be(string.Join("\n",
                "<Directions ReadIgnoredAttribute=\"ra\"><Count>1</Count><Item>1</Item><Normal>n</Normal><ReadIgnored>r</ReadIgnored><Tags><int>1</int></Tags><GetOnly><int>1</int></GetOnly></Directions>",
                "1,1,x,r,ra,1,x,x,1",
                "1,1,x,r,ra,1,x,x,1",
                "<Directions ReadIgnoredAttribute=\"ra\"><Count>1</Count><Item>1</Item><Normal>n</Normal><ReadIgnored>r</ReadIgnored><Tags><int>1</int></Tags><GetOnly><int>1</int></GetOnly></Directions>",
                "1,1,n,r,ra,1,w,wa,1",
                // As the default for every member, WhenWriting and WhenReading have no effect, as in System.Text.Json.
                "<Plain Code=\"c\"><Maybe " + Nil + "/><Name>n</Name><Tags><int>1</int></Tags></Plain>",
                "x,m,x,9",
                "<Plain Code=\"c\"><Maybe " + Nil + "/><Name>n</Name><Tags><int>1</int></Tags></Plain>",
                "x,m,x,9",
                "<Directions ReadIgnoredAttribute=\"ra\"><Count>1</Count><Item>1</Item><Normal>n</Normal><ReadIgnored>r</ReadIgnored><Tags><int>1</int></Tags><GetOnly><int>1</int></GetOnly></Directions>",
                "<Body>1</Body>1",
                "Pair { Name = x, Other = y }",
                "Pair { Name = x, Other = y }",
                "x",
                "x"));
        }

        [TestMethod]
        [DataRow("public sealed class Bad { [XmlIgnore] public required string Name { get; set; } }", "", "", DisplayName = "always, the required modifier")]
        [DataRow("public sealed class Bad { [XmlRequired] [XmlIgnore(Condition = XmlIgnoreCondition.Always)] public string Name { get; set; } = \"n\"; }", "", "", DisplayName = "always, the attribute")]
        [DataRow("public sealed class Bad { [XmlIgnore] public required string Name; }", "", "", DisplayName = "always, a required field the options leave out")]
        [DataRow("public sealed class Bad { [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name { get; set; } }", "", "", DisplayName = "when reading, the required modifier")]
        [DataRow("public sealed class Bad { [XmlRequired] [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"n\"; }", "", "", DisplayName = "when reading, the attribute")]
        [DataRow("public sealed class Bad { [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name; }", "", "", DisplayName = "when reading, a required field the options leave out")]
        [DataRow("public sealed class Bad { public Bad(string name) { Name = name; } [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlRequired] public readonly string Name; }", "[XmlSourceGenerationOptions(IncludeFields = true)]\n", "", DisplayName = "when reading, a field a constructor parameter fills")]
        [DataRow("public sealed class Bad { public Bad(string name, string other) { Name = name; } [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlRequired] public readonly string Name; }", "[XmlSourceGenerationOptions(IncludeFields = true)]\n", "(3,21): error XMLESS1102: Constructor parameter 'other' of 'Bad' is not a serialized member. Give it a default value.", DisplayName = "when reading, a field of a type the generator refuses")]
        public void IgnoreConditions_OnARequiredMember_AreLeftToTheAnalyzer(string types, string options, string refused)
        {
            // RequiredMemberAnalyzer reports XMLESS2100 for a property on every type, a type a context lists among them,
            // so the generator does not report it a second time. A field is bound only when the options include fields:
            // these leave fields out, or a parameter fills the field, or the type is refused for something else first,
            // and then that is all the generator reports.
            var source = "using CloudNimble.Text.Xml;\nusing CloudNimble.Text.Xml.Serialization;\n" + types + "\n" + options + "[XmlSerializable<Bad>]\ninternal partial class AppXmlContext : XmlSerializerContext\n{\n}\n";
            var (_, diagnostics, _) = GeneratorTestHost.Run(source);
            diagnostics.Where(d => d.Severity is not DiagnosticSeverity.Hidden).Select(d => d.ToString()).Should().Equal(refused.Length == 0 ? [] : [refused]);
        }

        [TestMethod]
        public void IgnoreConditions_OnARequiredField_AreReportedByTheGenerator_WhenTheContextIncludesFields()
        {
            // The analyzer cannot see the options, and a field is bound only when they include fields, so the generator
            // reports a required field that is never read on a type a context binds with fields included.
            var source = "using CloudNimble.Text.Xml;\nusing CloudNimble.Text.Xml.Serialization;\n"
                + "public sealed class Bad\n{\n"
                + "    [XmlIgnore] public required string Always;\n"
                + "    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Reading;\n"
                + "    [XmlRequired, XmlInclude, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] internal string Included = \"\";\n"
                + "    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Property { get; set; }\n"
                + "}\n"
                + "[XmlSourceGenerationOptions(IncludeFields = true)]\n[XmlSerializable<Bad>]\ninternal partial class AppXmlContext : XmlSerializerContext\n{\n}\n";
            var (_, diagnostics, _) = GeneratorTestHost.Run(source);
            diagnostics.Where(d => d.Severity is not DiagnosticSeverity.Hidden).Select(d => d.ToString()).Should().Equal(
                "(3,21): error XMLESS2100: 'Bad.Always' is required and has XmlIgnoreCondition.Always. Remove [XmlIgnore].",
                "(3,21): error XMLESS2100: 'Bad.Reading' is required and has XmlIgnoreCondition.WhenReading. Remove [XmlIgnore].",
                "(3,21): error XMLESS2100: 'Bad.Included' is required and has XmlIgnoreCondition.WhenReading. Remove [XmlIgnore].");
        }

        [TestMethod]
        public void IgnoreConditions_OnARequiredMember_AreTreatedAlike_ByTheContextAndByReflection()
        {
            // A required member that is ignored always or when reading is refused when the type is first used, to write
            // or to read, with the same exception for each condition. Each is an XMLESS2100 error, compiled here without
            // the analyzer, as a project that suppresses the error compiles it.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class Skipped
                {
                    [XmlIgnore]
                    public required string Name { get; set; }
                }

                public sealed class Refused
                {
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public required string Name { get; set; }
                }

                public sealed class MixedRefused
                {
                    [XmlMixed]
                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)]
                    public required List<XmlMixedContentItem> Content { get; set; }
                }

                [XmlSerializable<Skipped>]
                [XmlSerializable<Refused>]
                [XmlSerializable<MixedRefused>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    // Runs the same work through a generated context and through the reflection resolver, each with
                    // its own options, and reports one result when they agree.
                    private static string Same(Func<XmlSerializerOptions, string> generated, Func<XmlSerializerOptions, string> reflected)
                    {
                        string Run(Func<XmlSerializerOptions, string> work)
                        {
                            try
                            {
                                return work(new XmlSerializerOptions { OmitXmlDeclaration = true });
                            }
                            catch (Exception ex)
                            {
                                return ex.GetType().Name + ": " + ex.Message;
                            }
                        }

                        var fromContext = Run(generated);
                        var fromReflection = Run(reflected);
                        return fromContext == fromReflection ? fromContext : fromContext + " <> reflection: " + fromReflection;
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            Same(o => XmlSerializer.Serialize(new Skipped { Name = "n" }, new AppXmlContext(o).Skipped), o => XmlSerializer.Serialize(new Skipped { Name = "n" }, typeof(Skipped), o)),
                            Same(o => XmlSerializer.Deserialize("<Skipped><Name>x</Name></Skipped>", new AppXmlContext(o).Skipped)!.Name ?? "null",
                                o => ((Skipped)XmlSerializer.Deserialize("<Skipped><Name>x</Name></Skipped>", typeof(Skipped), o)!).Name ?? "null"),
                            Same(o => XmlSerializer.Serialize(new Refused { Name = "n" }, new AppXmlContext(o).Refused), o => XmlSerializer.Serialize(new Refused { Name = "n" }, typeof(Refused), o)),
                            Same(o => XmlSerializer.Deserialize("<Refused><Name>x</Name></Refused>", new AppXmlContext(o).Refused)!.Name,
                                o => ((Refused)XmlSerializer.Deserialize("<Refused><Name>x</Name></Refused>", typeof(Refused), o)!).Name),
                            Same(o => XmlSerializer.Deserialize("<MixedRefused>x</MixedRefused>", new AppXmlContext(o).MixedRefused)!.Content.Count.ToString(),
                                o => ((MixedRefused)XmlSerializer.Deserialize("<MixedRefused>x</MixedRefused>", typeof(MixedRefused), o)!).Content.Count.ToString()));
                    }
                }
                """).Should().Be(string.Join("\n",
                "InvalidOperationException: The member 'Name' on type 'Skipped' is required and has XmlIgnoreCondition.Always. Remove [XmlIgnoreAttribute].",
                "InvalidOperationException: The member 'Name' on type 'Skipped' is required and has XmlIgnoreCondition.Always. Remove [XmlIgnoreAttribute].",
                "InvalidOperationException: The member 'Name' on type 'Refused' is required and has XmlIgnoreCondition.WhenReading. Remove [XmlIgnoreAttribute].",
                "InvalidOperationException: The member 'Name' on type 'Refused' is required and has XmlIgnoreCondition.WhenReading. Remove [XmlIgnoreAttribute].",
                "InvalidOperationException: The member 'Content' on type 'MixedRefused' is required and has XmlIgnoreCondition.WhenReading. Remove [XmlIgnoreAttribute]."));
        }

        [TestMethod]
        public void RequiredMembersNeverRead_AreRefusedByTheBinder_AsTheAnalyzerReportsThem()
        {
            // The shapes of RequiredMemberAnalyzerTests, run through the serializer: what the binder refuses for being
            // required and never read, what it refuses first for something else, and what works. A type a context lists
            // runs through the context and through reflection, with the same options, and one result is reported when
            // they agree. Each is compiled here without the analyzer, as a project that suppresses XMLESS2100 compiles it.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class RequiredField { [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name; }
                public sealed class IgnoredField { [XmlIgnore] public required string Name; }
                public sealed class IncludedField { [XmlRequired, XmlInclude, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] internal string Name = "n"; }
                public sealed class Snake { public Snake(string full_name = "d") { FullName = full_name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string FullName { get; } }
                public sealed class SnakeOnly { public SnakeOnly(string full_name) { FullName = full_name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string FullName { get; } }
                public class Base { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = "n"; }
                public sealed class Derived : Base { public Derived(string name) { Name = name; } }
                [XmlDerivedType<Circle>] public abstract class Shape { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = "n"; }
                public abstract class Round : Shape { }
                public sealed class Circle : Round { public Circle(string name) { Name = name; } }
                public abstract class Plain { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = "n"; }
                public sealed class PlainChild : Plain { public PlainChild(string name) { Name = name; } }
                [XmlPolymorphic(InferClosedTypePolymorphism = true)] public abstract class Inferred { [XmlRequired, XmlIgnore] public string Code { get; set; } = ""; }
                public sealed class InferredChild : Inferred { }
                [XmlDerivedType<Impl>] public interface IShaped { [XmlRequired, XmlIgnore] string Name { get; set; } }
                public sealed class Impl : IShaped { public string Name { get; set; } = "n"; }
                public interface IUnshaped { [XmlRequired, XmlIgnore] string Name { get; set; } }
                public sealed class UnshapedImpl : IUnshaped { public string Name { get; set; } = "n"; }
                public sealed class Point { public int X { get; set; } }
                public sealed class MixedText { [XmlMixed, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Content { get; set; } = ""; }
                public sealed class ComplexAttribute { [XmlAttribute, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public Point P { get; set; } = new(); }
                public sealed class ComplexText { [XmlText, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public Point P { get; set; } = new(); }
                public sealed class ComplexAttributeIgnored { [XmlAttribute, XmlRequired, XmlIgnore] public Point P { get; set; } = new(); }
                public sealed class TwoPlaces { [XmlAttribute, XmlElement, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string P { get; set; } = ""; }
                public sealed class Beside { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = ""; [XmlAttribute] public List<string> Other { get; set; } = new(); }
                public sealed class Joined : XmlConverter<List<string>>
                {
                    public override List<string> Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options) { reader.Skip(); return new(); }
                    public override void Write(Utf8XmlWriter writer, List<string> value, XmlSerializerOptions options) { }
                }
                public sealed class Converted { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute, XmlConverter<Joined>] public List<string> Name { get; set; } = new(); }
                public sealed class NillableList { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(IsNullable = true)] public List<int> Name { get; set; } = new(); }
                public sealed class CodeConverter : XmlConverter<Code>
                {
                    public override Code Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options) { reader.Skip(); return default; }
                    public override void Write(Utf8XmlWriter writer, Code value, XmlSerializerOptions options) { }
                }
                [XmlConverter<CodeConverter>] public struct Code { public int Value { get; set; } }
                public sealed class TypeConverted { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public Code? Name { get; set; } }
                public sealed class CvConverter : XmlConverter<Cv>
                {
                    public override Cv Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options) { reader.Skip(); return new(); }
                    public override void Write(Utf8XmlWriter writer, Cv value, XmlSerializerOptions options) { writer.WriteStartElement("Cv"); writer.WriteEndElement(); }
                }
                [XmlConverter<CvConverter>] public sealed class Cv { [XmlRequired, XmlIgnore] public string Name { get; set; } = ""; }
                public sealed class Handle { [XmlRequired, XmlIgnore] public nint Value { get; set; } }
                public sealed class HandleRead { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public nint Value { get; set; } }
                public sealed class Extra { [XmlExtensionData, XmlRequired, XmlIgnore] public XmlExtensionData? Rest { get; set; } }
                public sealed class ExtraRead { [XmlExtensionData, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public XmlExtensionData? Rest { get; set; } }
                public sealed class IgnoredParameter { public IgnoredParameter(string name) { Name = name; } [XmlRequired, XmlIgnore] public string Name { get; } }
                public sealed class SetsMembers { [System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public SetsMembers() { Name = "s"; } [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name { get; set; } }
                public sealed class SetsMembersIgnored { [System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public SetsMembersIgnored() { Name = "s"; } [XmlIgnore] public required string Name { get; set; } }
                public sealed class OtherName { public OtherName(string other) { Name = other; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } }
                public sealed class OtherNameOptional { public OtherNameOptional(string other = "") { Name = other; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement("n")] public string Name { get; } }
                public sealed class NotChosen { public NotChosen() { Name = ""; } public NotChosen(string name) { Name = name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } }
                public sealed class Ambiguous { public Ambiguous(string name) { Name = name; } public Ambiguous(string name, int count) { Name = name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } }
                public sealed class Choice { public Choice(object n) { Value = n; } [XmlElement<int>("n"), XmlElement<string>("s")] public object Value { get; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement("w")] public string Name { get; } = ""; }
                public sealed class OneTyped { public OneTyped(object n) { Value = n; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement<int>("n")] public object Value { get; } }
                public sealed class ByCase { public ByCase(string name) { Name = name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string NAME { get; } = ""; }
                public sealed class ByRank { public ByRank(string name) { Name = name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } = ""; [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute] public string NAME { get; } = ""; }
                public sealed class ByOrder { public ByOrder(string name) { Name = name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlPropertyOrder(2)] public string Name { get; } = ""; [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(Order = 1)] public string NAME { get; } = ""; }
                public sealed class ByArrayOrder { public ByArrayOrder(List<string> tags) { Tags = tags; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public List<string> Tags { get; } = new(); [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(Order = -1)] public List<string> TAGS { get; } = new(); }
                public sealed class Bag : List<string> { [XmlRequired, XmlIgnore] public string Name { get; set; } = ""; }
                public sealed class Map : Dictionary<string, int> { [XmlRequired, XmlIgnore] public string Name { get; set; } = ""; }
                public sealed class PolicyNamed { public PolicyNamed(string full_name = "") { FullName = full_name; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute] public string FullName { get; } [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public string Body { get; } = ""; }
                public sealed class TextAndElement { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = ""; [XmlText] public string Body { get; set; } = ""; }
                public sealed class TwoTexts { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public string A { get; set; } = ""; [XmlCData] public string B { get; set; } = ""; }
                public sealed class TwoMixed { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> A { get; set; } = new(); [XmlMixed] public List<XmlMixedContentItem> B { get; set; } = new(); }
                public sealed class MixedAndElement { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> A { get; set; } = new(); public string B { get; set; } = ""; }
                public sealed class TwoExtra { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = ""; [XmlExtensionData] public XmlExtensionData? A { get; set; } [XmlExtensionData] public XmlExtensionData? B { get; set; } }
                public class VirtualBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public virtual string Name { get; set; } = "n"; }
                public sealed class PlainOverride : VirtualBase { public override string Name { get; set; } = "d"; }
                public sealed class RenamedOverride : VirtualBase { [XmlElement("x")] public override string Name { get; set; } = "d"; }
                public sealed class IgnoredOverride : VirtualBase { [XmlIgnore] public override string Name { get; set; } = "d"; }
                public class NewTypeOfVirtual : VirtualBase { [XmlIgnore] public new virtual int Name { get; set; } }
                public class NewVirtualOverPlain : PlainBase { [XmlIgnore] public new virtual string Name { get; set; } = "d"; }
                public abstract class AbstractBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public abstract string Name { get; set; } }
                public sealed class IgnoredAbstractOverride : AbstractBase { [XmlIgnore] public override string Name { get; set; } = "d"; }
                public class PlainBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = "n"; }
                public sealed class NewMember : PlainBase { public new string Name { get; set; } = "d"; }
                public sealed class IgnoredNewMember : PlainBase { [XmlIgnore] public new string Name { get; set; } = "d"; }
                public class IgnoredVirtualBase { [XmlRequired, XmlIgnore] public virtual string Name { get; set; } = "n"; }
                public sealed class OverrideOfIgnored : IgnoredVirtualBase { public override string Name { get; set; } = "d"; }
                public sealed class IgnoredOverrideOfIgnored : IgnoredVirtualBase { [XmlIgnore] public override string Name { get; set; } = "d"; }
                public class IgnoredPlainBase { [XmlRequired, XmlIgnore] public string Name { get; set; } = "n"; }
                public sealed class NewOfIgnored : IgnoredPlainBase { public new string Name { get; set; } = "d"; }
                public sealed class IgnoredNewOfIgnored : IgnoredPlainBase { [XmlIgnore] public new string Name { get; set; } = "d"; }
                public sealed class TwoIgnored { [XmlRequired, XmlIgnore] public string First { get; set; } = ""; [XmlRequired, XmlIgnore] public string Second { get; set; } = ""; }
                public class EarlyBase { [XmlRequired, XmlIgnore] public string Early { get; set; } = ""; }
                public sealed class LateDerived : EarlyBase { [XmlRequired, XmlIgnore] public string Late { get; set; } = ""; }
                public sealed class MixedIgnored { [XmlMixed, XmlIgnore] public required List<XmlMixedContentItem> Content { get; set; } }
                public sealed class FieldFilled { public FieldFilled(string name) { Name = name; } [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlRequired] public readonly string Name; }
                public sealed record Secretive(string Name, [property: XmlIgnore] string Secret);

                [XmlSerializable<RequiredField>]
                [XmlSerializable<IgnoredField>]
                [XmlSerializable<IncludedField>]
                [XmlSerializable<Snake>]
                [XmlSerializable<Base>]
                [XmlSerializable<Derived>]
                [XmlSerializable<Shape>]
                [XmlSerializable<Circle>]
                [XmlSerializable<PlainChild>]
                [XmlSerializable<IgnoredParameter>]
                [XmlSerializable<SetsMembers>]
                [XmlSerializable<NotChosen>]
                [XmlSerializable<ByCase>]
                [XmlSerializable<ByRank>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(PropertyNamingPolicy = XmlKnownNamingPolicy.SnakeCaseLower)]
                [XmlSerializable<Snake>]
                [XmlSerializable<SnakeOnly>]
                internal partial class SnakeXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Run(Func<string> work)
                    {
                        try
                        {
                            return work();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    // Runs the same work through a generated context and through the reflection resolver.
                    private static string Same(Func<string> generated, Func<string> reflected)
                    {
                        var fromContext = Run(generated);
                        var fromReflection = Run(reflected);
                        return fromContext == fromReflection ? fromContext : fromContext + " <> reflection: " + fromReflection;
                    }

                    private static XmlSerializerOptions Options(bool fields = false, XmlNamingPolicy? policy = null) => new() { OmitXmlDeclaration = true, IncludeFields = fields, PropertyNamingPolicy = policy };

                    private static string Write<T>(T value, Func<AppXmlContext, XmlTypeInfo<T>> info, XmlSerializerOptions options) =>
                        Same(() => XmlSerializer.Serialize(value, info(new AppXmlContext(options))), () => XmlSerializer.Serialize(value, typeof(T), options));

                    private static string Write<T>(T value, XmlSerializerOptions options) => Run(() => XmlSerializer.Serialize(value, typeof(T), options));

                    public static string Run()
                    {
                        var snake = Options(policy: XmlNamingPolicy.SnakeCaseLower);
                        return string.Join("\n",
                            // 1. A field is bound only when the options include fields, [XmlInclude] or not.
                            Write(new RequiredField { Name = "n" }, c => c.RequiredField, Options()),
                            Write(new RequiredField { Name = "n" }, c => c.RequiredField, Options(fields: true)),
                            Write(new IgnoredField { Name = "n" }, c => c.IgnoredField, Options()),
                            Write(new IgnoredField { Name = "n" }, c => c.IgnoredField, Options(fields: true)),
                            Write(new IncludedField(), c => c.IncludedField, Options()),
                            Write(new IncludedField(), c => c.IncludedField, Options(fields: true)),
                            // 2. A parameter fills a member by its C# name or its XML name, which a naming policy makes.
                            Same(() => XmlSerializer.Deserialize("<Snake><full_name>x</full_name></Snake>", new AppXmlContext(Options()).Snake)!.FullName,
                                () => ((Snake)XmlSerializer.Deserialize("<Snake><full_name>x</full_name></Snake>", typeof(Snake), Options())!).FullName),
                            Same(() => XmlSerializer.Deserialize("<snake><full_name>x</full_name></snake>", new SnakeXmlContext().Snake)!.FullName,
                                () => ((Snake)XmlSerializer.Deserialize("<snake><full_name>x</full_name></snake>", typeof(Snake), snake)!).FullName),
                            Same(() => XmlSerializer.Deserialize("<snake_only><full_name>x</full_name></snake_only>", new SnakeXmlContext().SnakeOnly)!.FullName,
                                () => ((SnakeOnly)XmlSerializer.Deserialize("<snake_only><full_name>x</full_name></snake_only>", typeof(SnakeOnly), snake)!).FullName),
                            Write(new SnakeOnly("x"), Options()),
                            // 3. A base type is bound with no constructor that fills the member, and an abstract one is
                            // bound only when it declares derived types.
                            Write(new Base(), c => c.Base, Options()),
                            Write(new Derived("x"), c => c.Derived, Options()),
                            Write<Shape>(new Circle("x"), c => c.Shape, Options()),
                            Write<Round>(new Circle("x"), Options()),
                            Write(new Circle("x"), c => c.Circle, Options()),
                            Write<Plain>(new PlainChild("x"), Options()),
                            Write(new PlainChild("x"), c => c.PlainChild, Options()),
                            Write<Inferred>(new InferredChild(), Options()),
                            Write<IShaped>(new Impl(), Options()),
                            Write(new Impl(), Options()),
                            Write<IUnshaped>(new UnshapedImpl(), Options()),
                            // 4. A member the binder refuses first for something else, and one it reaches.
                            Write(new MixedText(), Options()),
                            Write(new ComplexAttribute(), Options()),
                            Write(new ComplexText(), Options()),
                            Write(new ComplexAttributeIgnored(), Options()),
                            Write(new TwoPlaces(), Options()),
                            Write(new Beside(), Options()),
                            Write(new Converted(), Options()),
                            Write(new NillableList(), Options()),
                            Write(new TypeConverted(), Options()),
                            Write(new Handle(), Options()),
                            Write(new HandleRead(), Options()),
                            Write(new Extra(), Options()),
                            Write(new ExtraRead(), Options()),
                            // The constructor: a parameter of an ignored member, [SetsRequiredMembers], and parameters the binder refuses.
                            Write(new IgnoredParameter("x"), c => c.IgnoredParameter, Options()),
                            Write(new SetsMembers(), c => c.SetsMembers, Options()),
                            Write(new SetsMembersIgnored(), Options()),
                            Write(new OtherName("x"), Options()),
                            Write(new OtherNameOptional("x"), Options()),
                            Write(new NotChosen("x"), c => c.NotChosen, Options()),
                            Write(new Ambiguous("x"), Options()),
                            Write(new Choice(1), Options()),
                            Write(new OneTyped(1), Options()),
                            // Each parameter fills one member, in the order members are written.
                            Write(new ByCase("x"), c => c.ByCase, Options()),
                            Write(new ByRank("x"), c => c.ByRank, Options()),
                            Write(new ByOrder("x"), Options()),
                            Write(new ByArrayOrder(new List<string>()), Options()),
                            // Types the binder does not bind as objects.
                            Write(new Bag { "a" }, Options()),
                            Write(new Map { ["a"] = 1 }, Options()),
                            Write(new Cv(), Options()),
                            // A member named by a policy beside one named by its attributes, and content the binder refuses first.
                            Write(new PolicyNamed("x"), Options()),
                            Write(new PolicyNamed("x"), Options(policy: XmlNamingPolicy.SnakeCaseLower)),
                            Write(new TextAndElement(), Options()),
                            Write(new TwoTexts(), Options()),
                            Write(new TwoMixed(), Options()),
                            Write(new MixedAndElement(), Options()),
                            Write(new TwoExtra(), Options()),
                            // A member of a derived type with the same name takes the place of one of its base type.
                            Write(new PlainOverride(), Options()),
                            Write(new RenamedOverride(), Options()),
                            Write(new IgnoredOverride(), Options()),
                            Write(new NewTypeOfVirtual(), Options()),
                            Write(new NewMember(), Options()),
                            Write(new IgnoredNewMember(), Options()),
                            Write(new NewVirtualOverPlain(), Options()),
                            Write(new IgnoredAbstractOverride(), Options()),
                            Write(new OverrideOfIgnored(), Options()),
                            Write(new IgnoredOverrideOfIgnored(), Options()),
                            Write(new NewOfIgnored(), Options()),
                            Write(new IgnoredNewOfIgnored(), Options()),
                            // The first in declaration order is named, base types first; mixed content too.
                            Write(new TwoIgnored(), Options()),
                            Write(new LateDerived(), Options()),
                            Write(new MixedIgnored { Content = new() }, Options()),
                            // A field a parameter fills, and the parameter of an ignored member of a record.
                            Run(() => ((FieldFilled)XmlSerializer.Deserialize("<FieldFilled><Name>x</Name></FieldFilled>", typeof(FieldFilled), Options(fields: true))!).Name),
                            Run(() => (XmlSerializer.Deserialize<Secretive>("<Secretive><Name>x</Name><Secret>s</Secret></Secretive>", Options())!.Secret ?? "null") + " " + XmlSerializer.Serialize(new Secretive("x", "s"), Options())));
                    }
                }
                """).Should().Be(string.Join("\n",
                "<RequiredField/>",
                NeverRead("Name", "RequiredField", "WhenReading"),
                "<IgnoredField/>",
                NeverRead("Name", "IgnoredField", "Always"),
                "<IncludedField/>",
                NeverRead("Name", "IncludedField", "WhenReading"),
                NeverRead("FullName", "Snake", "WhenReading"),
                "x",
                "x",
                "NotSupportedException: The constructor parameter 'full_name' is not a serialized member. Give it a default value.",
                NeverRead("Name", "Base", "WhenReading"),
                "<Derived><Name>x</Name></Derived>",
                NeverRead("Name", "Shape", "WhenReading"),
                NeverRead("Name", "Shape", "WhenReading"),
                "<Circle><Name>x</Name></Circle>",
                "NotSupportedException: The type 'Plain' is not supported.",
                "<PlainChild><Name>x</Name></PlainChild>",
                NeverRead("Code", "Inferred", "Always"),
                NeverRead("Name", "IShaped", "Always"),
                "<Impl><Name>n</Name></Impl>",
                "NotSupportedException: The type 'IUnshaped' is not supported.",
                "NotSupportedException: Member 'MixedText.Content' is marked [XmlMixedAttribute] but is not a collection of XmlMixedContentItem.",
                "NotSupportedException: Member 'ComplexAttribute.P' has a complex type and is mapped as an XML attribute. Map it with [XmlElementAttribute].",
                "NotSupportedException: Member 'ComplexText.P' has a complex type and is mapped as XML text. Map it with [XmlElementAttribute].",
                NeverRead("P", "ComplexAttributeIgnored", "Always"),
                "NotSupportedException: Member 'TwoPlaces.P' is mapped as both an XML attribute and an element. Remove the attribute that maps it as an element.",
                "NotSupportedException: Member 'Beside.Other' has a complex type and is mapped as an XML attribute. Map it with [XmlElementAttribute].",
                NeverRead("Name", "Converted", "WhenReading"),
                NeverRead("Name", "NillableList", "WhenReading"),
                NeverRead("Name", "TypeConverted", "WhenReading"),
                NeverRead("Value", "Handle", "Always"),
                "NotSupportedException: The type 'System.IntPtr' is not supported.",
                NeverRead("Rest", "Extra", "Always"),
                "<ExtraRead/>",
                NeverRead("Name", "IgnoredParameter", "Always"),
                NeverRead("Name", "SetsMembers", "WhenReading"),
                NeverRead("Name", "SetsMembersIgnored", "Always"),
                "NotSupportedException: The constructor parameter 'other' is not a serialized member. Give it a default value.",
                NeverRead("Name", "OtherNameOptional", "WhenReading"),
                NeverRead("Name", "NotChosen", "WhenReading"),
                "NotSupportedException: The type 'Ambiguous' has more than one constructor that can bind its members. Mark only one with [XmlConstructorAttribute].",
                "NotSupportedException: The constructor parameter 'n' is not a serialized member. Give it a default value.",
                "<OneTyped><n>1</n></OneTyped>",
                NeverRead("NAME", "ByCase", "WhenReading"),
                NeverRead("Name", "ByRank", "WhenReading"),
                NeverRead("Name", "ByOrder", "WhenReading"),
                NeverRead("Tags", "ByArrayOrder", "WhenReading"),
                "<ArrayOfString><string>a</string></ArrayOfString>",
                "<Map><a>1</a></Map>",
                "<Cv><Cv/></Cv>",
                // FullName, whose XML name the policy makes, is filled by full_name only under snake_case, and the
                // analyzer reports only Body.
                NeverRead("FullName", "PolicyNamed", "WhenReading"),
                NeverRead("Body", "PolicyNamed", "WhenReading"),
                "NotSupportedException: The type 'TextAndElement' maps simple content and child elements. Use [XmlMixedAttribute] for mixed content.",
                "NotSupportedException: The type 'TwoTexts' maps more than one member to its text. Keep [XmlTextAttribute] and [XmlCDataAttribute] on one member.",
                "NotSupportedException: The type 'TwoMixed' has more than one [XmlMixedAttribute].",
                "NotSupportedException: The type 'MixedAndElement' maps [XmlMixedAttribute] with other element or text members.",
                "NotSupportedException: The type 'TwoExtra' has more than one [XmlExtensionDataAttribute].",
                "<PlainOverride><Name>d</Name></PlainOverride>",
                NeverRead("Name", "VirtualBase", "WhenReading"),
                "<IgnoredOverride/>",
                NeverRead("Name", "VirtualBase", "WhenReading"),
                "<NewMember><Name>d</Name></NewMember>",
                NeverRead("Name", "PlainBase", "WhenReading"),
                NeverRead("Name", "PlainBase", "WhenReading"),
                "<IgnoredAbstractOverride/>",
                "<OverrideOfIgnored><Name>d</Name></OverrideOfIgnored>",
                "<IgnoredOverrideOfIgnored/>",
                "<NewOfIgnored><Name>d</Name></NewOfIgnored>",
                NeverRead("Name", "IgnoredPlainBase", "Always"),
                NeverRead("First", "TwoIgnored", "Always"),
                NeverRead("Early", "EarlyBase", "Always"),
                NeverRead("Content", "MixedIgnored", "Always"),
                "x",
                "null <Secretive><Name>x</Name></Secretive>"));

            static string NeverRead(string member, string type, string condition) =>
                "InvalidOperationException: The member '" + member + "' on type '" + type + "' is required and has XmlIgnoreCondition." + condition + ". Remove [XmlIgnoreAttribute].";
        }

        [TestMethod]
        public void DictionaryMembers_AreNamedByXmlElement_AndNotByXmlArrayOrXmlArrayItem()
        {
            // A dictionary is written as one element that holds an element for each entry, named by its key. There is
            // no wrapper and no item name: [XmlElement] names the member's element, as it names any member's, and
            // [XmlArray] and [XmlArrayItem], which name the wrapper and the items of a collection, change nothing.
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                public sealed class Plain { public Dictionary<string, int> Map { get; set; } = new() { ["a"] = 1 }; }
                public sealed class Items { [XmlArrayItem("x")] public Dictionary<string, int> Map { get; set; } = new() { ["a"] = 1 }; }
                public sealed class Element { [XmlElement("x")] public Dictionary<string, int> Map { get; set; } = new() { ["a"] = 1 }; }
                public sealed class Wrapper { [XmlArray("w")] public Dictionary<string, int> Map { get; set; } = new() { ["a"] = 1 }; }

                [XmlSerializable<Plain>]
                [XmlSerializable<Items>]
                [XmlSerializable<Element>]
                [XmlSerializable<Wrapper>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Options() => new() { OmitXmlDeclaration = true };

                    // Writes the value and reads a document through a generated context and through the reflection
                    // resolver, and reports one result when they agree.
                    private static string Same<T>(T value, string document, Func<AppXmlContext, XmlTypeInfo<T>> info, Func<T, Dictionary<string, int>> map)
                    {
                        var fromContext = XmlSerializer.Serialize(value, info(new AppXmlContext(Options()))) + " " + string.Join(",", map(XmlSerializer.Deserialize(document, info(new AppXmlContext(Options())))!));
                        var fromReflection = XmlSerializer.Serialize(value, typeof(T), Options()) + " " + string.Join(",", map((T)XmlSerializer.Deserialize(document, typeof(T), Options())!));
                        return fromContext == fromReflection ? fromContext : fromContext + " <> reflection: " + fromReflection;
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            Same(new Plain(), "<Plain><Map><b>2</b></Map></Plain>", c => c.Plain, v => v.Map),
                            Same(new Items(), "<Items><Map><b>2</b></Map></Items>", c => c.Items, v => v.Map),
                            Same(new Element(), "<Element><x><b>2</b></x></Element>", c => c.Element, v => v.Map),
                            Same(new Wrapper(), "<Wrapper><Map><b>2</b></Map></Wrapper>", c => c.Wrapper, v => v.Map),
                            Same(new Wrapper(), "<Wrapper><w><b>2</b></w></Wrapper>", c => c.Wrapper, v => v.Map));
                    }
                }
                """).Should().Be(string.Join("\n",
                "<Plain><Map><a>1</a></Map></Plain> [b, 2]",
                "<Items><Map><a>1</a></Map></Items> [b, 2]",
                "<Element><x><a>1</a></x></Element> [b, 2]",
                "<Wrapper><Map><a>1</a></Map></Wrapper> [b, 2]",
                "<Wrapper><Map><a>1</a></Map></Wrapper> [a, 1]"));
        }

        [TestMethod]
        public void UnknownTypeHandling_IsFollowed()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class Holder
                {
                    public object? Any { get; set; }

                    [XmlArray]
                    public List<object?> Items { get; set; } = new();
                }

                [XmlSerializable<Holder>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(UnknownTypeHandling = XmlUnknownTypeHandling.XmlNode, PreferredObjectCreationHandling = XmlObjectCreationHandling.Populate)]
                [XmlSerializable<Holder>]
                internal partial class SeededContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Show(Holder holder) => (holder.Any?.GetType().Name ?? "null") + "," + string.Join(";", System.Linq.Enumerable.Select(holder.Items, item => item?.GetType().Name ?? "null"));

                    private static string Read(XmlUnknownTypeHandling handling)
                    {
                        const string xml = "<Holder><Any><b>1</b></Any><Items><anyType>2</anyType><anyType xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Items></Holder>";
                        var generated = Show(XmlSerializer.Deserialize(xml, new AppXmlContext(new XmlSerializerOptions { UnknownTypeHandling = handling }).Holder)!);
                        var reflected = Show((Holder)XmlSerializer.Deserialize(xml, typeof(Holder), new XmlSerializerOptions { UnknownTypeHandling = handling })!);
                        return generated == reflected ? generated : generated + " <> reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        return Read(XmlUnknownTypeHandling.XmlElement) + "\n" + Read(XmlUnknownTypeHandling.XmlNode) + "\n" + Write(XmlUnknownTypeHandling.XmlElement) + "\n" + Write(XmlUnknownTypeHandling.XmlNode);
                    }

                    private static string Write(XmlUnknownTypeHandling handling)
                    {
                        const string xml = "<Holder><Any id=\"7\"><b>1</b></Any><Items><anyType>2</anyType><anyType xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Items></Holder>";
                        var info = new AppXmlContext(new XmlSerializerOptions { UnknownTypeHandling = handling, OmitXmlDeclaration = true }).Holder;
                        return XmlSerializer.Serialize(XmlSerializer.Deserialize(xml, info)!, info);
                    }
                }
                """).Should().Be(
                    "XmlElement,XmlElement;null\nXmlElementNode,XmlElementNode;null\n" +
                    "<Holder><Any id=\"7\"><b>1</b></Any><Items><anyType>2</anyType><anyType xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Items></Holder>\n" +
                    "<Holder><Any id=\"7\"><b>1</b></Any><Items><anyType>2</anyType><anyType xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Items></Holder>");
        }

        [TestMethod]
        public void LayoutSettings_AreFollowedByAGeneratedContext()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class Styled
                {
                    [XmlAttribute]
                    public string Code { get; set; } = "";

                    [XmlAttribute]
                    public int Id { get; set; }

                    [XmlArray]
                    public List<string> Lines { get; set; } = new();

                    public string? Note { get; set; }

                    public string Text { get; set; } = "";
                }

                [XmlSerializable<Styled>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    public static string Run()
                    {
                        XmlSerializerOptions Options() => new XmlSerializerOptions
                        {
                            AttributeStyle = XmlAttributeStyle.PerLine,
                            EmptyElementStyle = XmlEmptyElementStyle.SelfClosingWithSpace,
                            NewLine = "\r\n",
                            OmitXmlDeclaration = true,
                        };
                        var value = new Styled { Code = "c", Id = 7, Text = "one\ntwo" };
                        var generated = XmlSerializer.Serialize(value, new AppXmlContext(Options()).Styled);
                        var reflected = XmlSerializer.Serialize(value, Options());
                        var read = XmlSerializer.Deserialize(generated, new AppXmlContext(Options()).Styled)!;
                        return (generated == reflected ? generated : generated + " <> reflection: " + reflected) + "|" + read.Text.Replace("\n", "<LF>");
                    }
                }
                """).Should().Be(

                    // Nothing is indented, so Note is on the line that starts with the eight blanks before Id,
                    // and its second line has those and six more for "<Note ".
                    "<Styled Code=\"c\"\r\n        Id=\"7\"><Lines /><Note xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"\r\n              xsi:nil=\"true\" /><Text>one\r\ntwo</Text></Styled>|one<LF>two");
        }

        [TestMethod]
        public void EverySeed_ReachesTheOptionsOfTheDefaultContext()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public enum Level
                {
                    Low,
                    High,
                }

                public sealed class Item
                {
                    public Item? Child { get; set; }

                    public readonly int Fixed = 3;

                    public Level Level { get; set; }

                    public List<Level> Levels { get; set; } = new();

                    [XmlAttribute]
                    public Level Mark { get; set; }

                    public Level? Maybe { get; set; }

                    public string Name { get; set; } = "";

                    public string ReadOnly => "ro";
                }

                [XmlSourceGenerationOptions(
                    EmitByteOrderMark = true,
                    EnumHandling = XmlEnumHandling.Integer,
                    IgnoreReadOnlyFields = true,
                    IgnoreReadOnlyProperties = true,
                    IncludeFields = true,
                    MaxDepth = 3,
                    PropertyNameCaseInsensitive = true,
                    XmlVersion = XmlVersion.Version11)]
                [XmlSerializable<Item>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                // This seed leaves the write fast path in use, so the fast path is what writes the enumerations.
                [XmlSourceGenerationOptions(EnumHandling = XmlEnumHandling.Integer, OmitXmlDeclaration = true)]
                [XmlSerializable<Item>]
                internal partial class EnumXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Same() => new XmlSerializerOptions
                    {
                        EmitByteOrderMark = true,
                        EnumHandling = XmlEnumHandling.Integer,
                        IgnoreReadOnlyFields = true,
                        IgnoreReadOnlyProperties = true,
                        IncludeFields = true,
                        MaxDepth = 3,
                        PropertyNameCaseInsensitive = true,
                        XmlVersion = XmlVersion.Version11,
                    };

                    private static string Text(byte[] bytes) => System.Text.Encoding.UTF8.GetString(bytes).Replace("﻿", "<BOM>");

                    private static string Thrown(Action action)
                    {
                        try
                        {
                            action();
                            return "nothing was thrown";
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    public static string Run()
                    {
                        var options = AppXmlContext.Default.Options;
                        var value = new Item { Level = Level.High, Levels = { Level.Low, Level.High }, Mark = Level.High, Maybe = Level.High, Name = "n" };
                        var deep = new Item { Child = new Item { Child = new Item { Child = new Item() } } };

                        var generated = Text(XmlSerializer.SerializeToUtf8Bytes(value, AppXmlContext.Default.Item));
                        var reflected = Text(XmlSerializer.SerializeToUtf8Bytes(value, Same()));
                        var generatedDepth = Thrown(() => XmlSerializer.Serialize(deep, AppXmlContext.Default.Item));
                        var reflectedDepth = Thrown(() => XmlSerializer.Serialize(deep, Same()));
                        var fast = XmlSerializer.Serialize(value, EnumXmlContext.Default.Item);
                        var slow = XmlSerializer.Serialize(value, new XmlSerializerOptions { EnumHandling = XmlEnumHandling.Integer, OmitXmlDeclaration = true });

                        return string.Join("\n",
                            options.EmitByteOrderMark + "," + options.EnumHandling + "," + options.IgnoreReadOnlyFields + "," + options.IgnoreReadOnlyProperties + "," + options.MaxDepth + "," + options.PropertyNameCaseInsensitive + "," + options.XmlVersion,
                            generated == reflected ? generated : generated + " <> reflection: " + reflected,
                            XmlSerializer.Deserialize("<Item MARK=\"1\"><NAME>x</NAME><level>1</level></Item>", AppXmlContext.Default.Item)!.Name,
                            generatedDepth == reflectedDepth ? generatedDepth : generatedDepth + " <> reflection: " + reflectedDepth,
                            fast == slow ? fast : fast + " <> reflection: " + slow);
                    }
                }
                """).Should().Be(
                    "True,Integer,True,True,3,True,Version11\n" +
                    "<BOM><?xml version=\"1.1\" encoding=\"utf-8\"?><Item Mark=\"1\"><Child xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Level>1</Level><Levels>0</Levels><Levels>1</Levels><Maybe>1</Maybe><Name>n</Name></Item>\n" +
                    "x\n" +
                    "XmlException: MaxDepth exceeded (3). Path: /Item/Child/Child.\n" +
                    "<Item Mark=\"1\"><Child xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Level>1</Level><Levels>0</Levels><Levels>1</Levels><Maybe>1</Maybe><Name>n</Name><ReadOnly>ro</ReadOnly></Item>");
        }

        [TestMethod]
        public void ElementNamespaces_AreFollowedByAGeneratedContext()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                [XmlDerivedType<Circle>("shape", Namespace = "urn:round")]
                [XmlDerivedType<Square>("shape", Namespace = "urn:square")]
                public abstract class Shape
                {
                }

                public sealed class Circle : Shape
                {
                    public int Radius { get; set; }
                }

                public sealed class Square : Shape
                {
                    public int Side { get; set; }
                }

                public sealed class Drawing
                {
                    [XmlArray(Namespace = "urn:w")]
                    [XmlArrayItem("i", Namespace = "urn:i")]
                    public List<int> Numbers { get; set; } = new();

                    [XmlArray]
                    public List<Shape> Shapes { get; set; } = new();
                }

                [XmlSourceGenerationOptions(OmitXmlDeclaration = true)]
                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    public static string Run()
                    {
                        var value = new Drawing { Numbers = { 1 }, Shapes = { new Circle { Radius = 2 }, new Square { Side = 3 } } };
                        var generated = XmlSerializer.Serialize(value, AppXmlContext.Default.Drawing);
                        var reflected = XmlSerializer.Serialize(value, new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(generated, AppXmlContext.Default.Drawing)!;
                        return (generated == reflected ? generated : generated + " <> reflection: " + reflected)
                            + "|" + read.Numbers[0] + "," + read.Shapes[0].GetType().Name + "," + read.Shapes[1].GetType().Name;
                    }
                }
                """).Should().Be(
                    "<Drawing><Numbers xmlns=\"urn:w\"><i xmlns=\"urn:i\">1</i></Numbers><Shapes><shape xmlns=\"urn:round\"><Radius>2</Radius></shape><shape xmlns=\"urn:square\"><Side>3</Side></shape></Shapes></Drawing>|1,Circle,Square");
        }

        [TestMethod]
        public void ClosedTypes_AreInferredByAGeneratedContext()
        {
            // The compiler says which types derive from a closed type, for one compiled here as for one in a
            // referenced assembly, and the generator asks it.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + ClosedTypes + """
                public closed class Shape
                {
                }

                public sealed class Circle : Shape
                {
                    public int Radius { get; set; }
                }

                public closed class Polygon : Shape
                {
                    public int Sides { get; set; }
                }

                public sealed class Square : Polygon
                {
                }

                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Shape> Shapes { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Options(bool infer) => new XmlSerializerOptions { InferClosedTypePolymorphism = infer, OmitXmlDeclaration = true };

                    private static string Thrown(Func<string> action)
                    {
                        try
                        {
                            return action();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    private static string Same(string generated, string reflected)
                    {
                        return generated == reflected ? generated : generated + " <> reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        const string document = "<Drawing><Shapes><Circle><Radius>1</Radius></Circle><Square><Sides>4</Sides></Square></Shapes></Drawing>";
                        var value = new Drawing { Shapes = { new Circle { Radius = 1 }, new Square { Sides = 4 } } };
                        var generated = Thrown(() => XmlSerializer.Serialize(value, new AppXmlContext(Options(true)).Drawing));
                        var reflected = Thrown(() => XmlSerializer.Serialize(value, Options(true)));
                        var read = Thrown(() => string.Join(",", XmlSerializer.Deserialize(document, new AppXmlContext(Options(true)).Drawing)!.Shapes.ConvertAll(shape => shape.GetType().Name)));
                        var readReflected = Thrown(() => string.Join(",", XmlSerializer.Deserialize<Drawing>(document, Options(true))!.Shapes.ConvertAll(shape => shape.GetType().Name)));
                        var generatedOff = Thrown(() => XmlSerializer.Serialize(value, new AppXmlContext(Options(false)).Drawing));
                        var reflectedOff = Thrown(() => XmlSerializer.Serialize(value, Options(false)));
                        return string.Join("\n", Same(generated, reflected), Same(read, readReflected), Same(generatedOff, reflectedOff));
                    }
                }
                """).Should().Be(
#if NET11_0_OR_GREATER
                    "<Drawing><Shapes><Circle><Radius>1</Radius></Circle><Square><Sides>4</Sides></Square></Shapes></Drawing>\n" +
                    "Circle,Square\n" +
                    "NotSupportedException: The type 'Shape' is not supported.");
#else
                    // Before .NET 11 no derived type of a closed type is inferred, and a closed class is abstract.
                    "NotSupportedException: The type 'Shape' is not supported.\n" +
                    "NotSupportedException: The type 'Shape' is not supported.\n" +
                    "NotSupportedException: The type 'Shape' is not supported.");
#endif
        }

        [TestMethod]
        public void GenericClosedTypesInANamespace_AreInferredByAGeneratedContext_WithTheirTypeArguments()
        {
            // A box of int has Full<int> and IntBox; a box of string has only Full<string>. Pair derives from a box of
            // a pair, so it is no derived type of either.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + ClosedTypes + """
                namespace Lib
                {
                    public closed class Box<T>
                    {
                    }

                    public sealed class Full<T> : Box<T>
                    {
                        public T? Item { get; set; }
                    }

                    public sealed class IntBox : Box<int>
                    {
                    }

                    public sealed class Pair<A, B> : Box<KeyValuePair<A, B>>
                    {
                    }
                }

                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Lib.Box<int>> Ints { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Box<string>> Texts { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Thrown(Func<string> action)
                    {
                        try
                        {
                            return action();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    public static string Run()
                    {
                        const string document = "<Drawing><Ints><Full><Item>1</Item></Full><IntBox/></Ints><Texts><Full><Item>a</Item></Full></Texts></Drawing>";
                        var value = new Drawing { Ints = { new Lib.Full<int> { Item = 1 }, new Lib.IntBox() }, Texts = { new Lib.Full<string> { Item = "a" } } };
                        var context = new AppXmlContext(new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true });
                        var generated = Thrown(() => XmlSerializer.Serialize(value, context.Drawing));
                        var reflected = Thrown(() => XmlSerializer.Serialize(value, new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true }));
                        var read = Thrown(() =>
                        {
                            var drawing = XmlSerializer.Deserialize(document, context.Drawing)!;
                            return drawing.Ints[0].GetType().Name + "," + drawing.Ints[1].GetType().Name + "," + drawing.Texts[0].GetType().Name;
                        });
                        return (generated == reflected ? generated : generated + " <> reflection: " + reflected) + "|" + read;
                    }
                }
                """ + Compare).Should().Be(
#if NET11_0_OR_GREATER
                    "<Drawing><Ints><Full><Item>1</Item></Full><IntBox/></Ints><Texts><Full><Item>a</Item></Full></Texts></Drawing>|Full`1,IntBox,Full`1");
#else
                    // Before .NET 11 no derived type of a closed type is inferred, and a closed class is abstract.
                    "NotSupportedException: The type 'Lib.Box`1[System.Int32]' is not supported.|NotSupportedException: The type 'Lib.Box`1[System.Int32]' is not supported.");
#endif
        }

        [TestMethod]
        public void ClosedTypes_OfTheNet11BaseLibrary_AreReachedByTheGeneratedContext_OnEveryHost()
        {
            // A closed type that derives from a closed type cannot be created, so the types derived from it stand in
            // its place: the context reaches Circle and Square, and not Polygon.
            var (_, diagnostics, generated) = GeneratorTestHost.RunOnNet11("#nullable enable\n" + Usings + """
                public closed class Shape
                {
                }

                public sealed class Circle : Shape
                {
                    public int Radius { get; set; }
                }

                public closed class Polygon : Shape
                {
                    public int Sides { get; set; }
                }

                public sealed class Square : Polygon
                {
                }

                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Shape> Shapes { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }
                """);

            diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            generated.SelectMany(tree => tree.ToString().Split('\n'))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("private XmlTypeInfo<global::", System.StringComparison.Ordinal) && !line.StartsWith("private XmlTypeInfo<global::System", System.StringComparison.Ordinal))
                .Order(System.StringComparer.Ordinal)
                .Should().Equal(
                    "private XmlTypeInfo<global::Circle>? _Circle;",
                    "private XmlTypeInfo<global::Drawing>? _Drawing;",
                    "private XmlTypeInfo<global::Shape>? _Shape;",
                    "private XmlTypeInfo<global::Square>? _Square;");
        }

        [TestMethod]
        public void GenericClosedTypes_OfTheNet11BaseLibrary_AreConstructedByTheGeneratedContext_OnEveryHost()
        {
            // The generator reads the compilation, so a compilation against the .NET 11 base library has closed types
            // whatever runtime runs the generator. Each generic derived type is constructed with the type arguments it
            // passes to the closed type it stands for. Pair derives from a box of a pair, and Half from a duo whose
            // second argument is int, so neither is a derived type of these boxes or of a duo of int and string.
            var (_, diagnostics, generated) = GeneratorTestHost.RunOnNet11("#nullable enable\n" + Usings + """
                namespace Lib
                {
                    public closed class Box<T>
                    {
                    }

                    public sealed class Full<T> : Box<T>
                    {
                        public T? Item { get; set; }
                    }

                    public sealed class IntBox : Box<int>
                    {
                    }

                    public sealed class Pair<A, B> : Box<KeyValuePair<A, B>>
                    {
                    }

                    public closed class Duo<X, Y>
                    {
                    }

                    public sealed class Same<A, B> : Duo<A, B>
                    {
                    }

                    public sealed class Half<A> : Duo<A, int>
                    {
                    }
                }

                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Lib.Box<int>> Ints { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Box<string>> Texts { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<int, string>> Duos { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }
                """);

            diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            generated.SelectMany(tree => tree.ToString().Split('\n'))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("XmlMetadataServices.RegisterClosedDerivedType<", System.StringComparison.Ordinal))
                .Should().Equal(
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Box<int>, global::Lib.Full<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Box<string>, global::Lib.Full<string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, string>, global::Lib.Same<int, string>>();");
        }

        [TestMethod]
        public void GenericDerivedTypes_ThatPassTheirTypeParametersInOtherShapes_AreInferredByAGeneratedContext()
        {
            // Each derived type is given the type arguments it passes to the duo, wherever it passes them: in another
            // order, once fixed, twice, inside a list or an array, through a closed type between, or from the type
            // that holds it.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + ClosedTypes + GenericClosedShapes + Names + """
                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Lib.Duo<int, string>> IntText { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<int, int>> IntInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<List<int>, int>> ListInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<List<int>, string>> ListText { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<int[], int>> ArrayInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<string, long>> TextLong { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<string, short>> TextShort { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Options() => new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true };

                    private static string Same(string generated, string reflected) => generated == reflected ? generated : generated + " <> reflection: " + reflected;

                    private static string Show(Drawing drawing) => string.Join(" ", Names.Of(drawing.IntText), Names.Of(drawing.IntInt), Names.Of(drawing.ListInt), Names.Of(drawing.ListText), Names.Of(drawing.ArrayInt), Names.Of(drawing.TextLong), Names.Of(drawing.TextShort));

                    private static string Thrown(Func<string> action)
                    {
                        try
                        {
                            return action();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    public static string Run()
                    {
                        const string document = "<Drawing><IntText><Same/><Flip><First>a</First></Flip></IntText><IntInt><Same/><Flip><First>1</First></Flip><Half/><Twin/></IntInt>"
                            + "<ListInt><Half/><Wrap/></ListInt><ListText><Nest/></ListText><ArrayInt><Grid/></ArrayInt><TextLong><Leaf/></TextLong><TextShort><Inner/></TextShort></Drawing>";
                        const string refused = "<Drawing><IntText><Half/></IntText></Drawing>";
                        var value = new Drawing
                        {
                            IntText = { new Lib.Same<int, string>(), new Lib.Flip<string, int> { First = "a" } },
                            IntInt = { new Lib.Same<int, int>(), new Lib.Flip<int, int> { First = 1 }, new Lib.Half<int>(), new Lib.Twin<int>() },
                            ListInt = { new Lib.Half<List<int>>(), new Lib.Wrap<int>() },
                            ListText = { new Lib.Nest<int>() },
                            ArrayInt = { new Lib.Grid<int>() },
                            TextLong = { new Lib.Leaf<string>() },
                            TextShort = { new Lib.Outer<string>.Inner() },
                        };
                        var generated = Thrown(() => XmlSerializer.Serialize(value, new AppXmlContext(Options()).Drawing));
                        var reflected = Thrown(() => XmlSerializer.Serialize(value, Options()));
                        var read = Thrown(() => Show(XmlSerializer.Deserialize(document, new AppXmlContext(Options()).Drawing)!));
                        var readReflected = Thrown(() => Show(XmlSerializer.Deserialize<Drawing>(document, Options())!));
                        var refusedByContext = Thrown(() => Show(XmlSerializer.Deserialize(refused, new AppXmlContext(Options()).Drawing)!));
                        var refusedByReflection = Thrown(() => Show(XmlSerializer.Deserialize<Drawing>(refused, Options())!));
                        return string.Join("\n", Same(generated, reflected), Same(read, readReflected), Same(refusedByContext, refusedByReflection));
                    }
                }
                """).Should().Be(
#if NET11_0_OR_GREATER
                    "<Drawing><IntText><Same/><Flip><First>a</First></Flip></IntText><IntInt><Same/><Flip><First>1</First></Flip><Half/><Twin/></IntInt>"
                    + "<ListInt><Half/><Wrap/></ListInt><ListText><Nest/></ListText><ArrayInt><Grid/></ArrayInt><TextLong><Leaf/></TextLong><TextShort><Inner/></TextShort></Drawing>\n"
                    + "[Same<Int32,String> Flip<String,Int32>] [Same<Int32,Int32> Flip<Int32,Int32> Half<Int32> Twin<Int32>] [Half<List<Int32>> Wrap<Int32>] [Nest<Int32>] [Grid<Int32>] [Leaf<String>] [Inner<String>]\n"
                    + "XmlException: The type 'Lib.Duo`2[System.Int32,System.String]' is abstract or an interface, so the element must identify one of its derived types. "
                    + "Path: /Drawing/IntText/DuoOfInt32String[0] | LineNumber: 1 | BytePositionInLine: 26.");
#else
                    // Before .NET 11 no derived type of a closed type is inferred, and a closed class is abstract.
                    "NotSupportedException: The type 'Lib.Duo`2[System.Int32,System.String]' is not supported.\n" +
                    "NotSupportedException: The type 'Lib.Duo`2[System.Int32,System.String]' is not supported.\n" +
                    "NotSupportedException: The type 'Lib.Duo`2[System.Int32,System.String]' is not supported.");
#endif
        }

        [TestMethod]
        public void GenericDerivedTypes_ThatPassTheirTypeParametersInOtherShapes_AreConstructedByTheGeneratedContext_OnEveryHost()
        {
            // A context names each constructed derived type, because the runtime cannot construct one under Native
            // AOT. Mid is closed, so it is named with the duo it derives from and Leaf with it.
            var (_, diagnostics, generated) = GeneratorTestHost.RunOnNet11("#nullable enable\n" + Usings + GenericClosedShapes + """
                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Lib.Duo<int, string>> IntText { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<int, int>> IntInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<List<int>, int>> ListInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<List<int>, string>> ListText { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<int[], int>> ArrayInt { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<string, long>> TextLong { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Duo<string, short>> TextShort { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }
                """);

            diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            generated.SelectMany(tree => tree.ToString().Split('\n'))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("XmlMetadataServices.RegisterClosedDerivedType<", System.StringComparison.Ordinal))
                .Order(System.StringComparer.Ordinal)
                .Should().Equal(
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, int>, global::Lib.Flip<int, global::System.Collections.Generic.List<int>>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, int>, global::Lib.Half<global::System.Collections.Generic.List<int>>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, int>, global::Lib.Same<global::System.Collections.Generic.List<int>, int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, int>, global::Lib.Wrap<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, string>, global::Lib.Flip<string, global::System.Collections.Generic.List<int>>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, string>, global::Lib.Nest<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<global::System.Collections.Generic.List<int>, string>, global::Lib.Same<global::System.Collections.Generic.List<int>, string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, int>, global::Lib.Flip<int, int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, int>, global::Lib.Half<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, int>, global::Lib.Same<int, int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, int>, global::Lib.Twin<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, string>, global::Lib.Flip<string, int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int, string>, global::Lib.Same<int, string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int[], int>, global::Lib.Flip<int, int[]>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int[], int>, global::Lib.Grid<int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int[], int>, global::Lib.Half<int[]>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<int[], int>, global::Lib.Same<int[], int>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, long>, global::Lib.Flip<long, string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, long>, global::Lib.Mid<string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, long>, global::Lib.Same<string, long>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, short>, global::Lib.Flip<short, string>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, short>, global::Lib.Outer<string>.Inner>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Duo<string, short>, global::Lib.Same<string, short>>();",
                    "XmlMetadataServices.RegisterClosedDerivedType<global::Lib.Mid<string>, global::Lib.Leaf<string>>();");
        }

        [TestMethod]
        public void GenericDerivedTypes_WhoseConstraintTheArgumentsBreak_AreLeftOutByAGeneratedContext()
        {
            // A derived type whose constraint the arguments of the closed type break is no derived type of it. The
            // context cannot name it, and the reflection resolver leaves it out too.
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + ClosedTypes + ConstrainedClosedTypes + Names + """
                public static class Use
                {
                    private static XmlSerializerOptions Options() => new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true };

                    private static string Same(string generated, string reflected) => generated == reflected ? generated : generated + " <> reflection: " + reflected;

                    private static string Show(Drawing drawing) => string.Join(" ",
                        Names.Of(drawing.IntText), Names.Of(drawing.TextInt), Names.Of(drawing.IntInt), Names.Of(drawing.TextText), Names.Of(drawing.PointInt), Names.Of(drawing.ArrayInt),
                        Names.Of(drawing.ShapeInt), Names.Of(drawing.SquareInt), Names.Of(drawing.ListInt), Names.Of(drawing.NullableInt), Names.Of(drawing.LockedInt), Names.Of(drawing.TextObject),
                        Names.Of(drawing.ObjectText), Names.Of(drawing.IntObject), Names.Of(drawing.IntLong), Names.Of(drawing.RowsInt));

                    private static string Thrown(Func<string> action)
                    {
                        try
                        {
                            return action();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    public static string Run()
                    {
                        const string document = "<Drawing><IntText><Valued/><Plain/><Made/></IntText><TextInt><Classy/></TextInt><IntInt><Valued/><Plain/><Made/><Sorted/><Wider/></IntInt>"
                            + "<TextText><Classy/><Sorted/><Wider/></TextText><PointInt><Valued/><Made/></PointInt><ArrayInt><Classy/></ArrayInt><ShapeInt><Classy/><Shaped/></ShapeInt>"
                            + "<SquareInt><Made/><Classy/><Shaped/></SquareInt><ListInt><Made/><Classy/></ListInt><NullableInt><Made/></NullableInt><LockedInt><Classy/></LockedInt>"
                            + "<TextObject><Classy/><Wider/></TextObject><ObjectText><Made/><Classy/></ObjectText><IntObject><Valued/><Plain/><Made/><Wider/></IntObject>"
                            + "<IntLong><Valued/><Plain/><Made/></IntLong><RowsInt><Made/><Classy/><Rows/></RowsInt></Drawing>";
                        const string refused = "<Drawing><PointInt><Plain/></PointInt></Drawing>";
                        var value = new Drawing
                        {
                            IntText = { new Lib.Valued<int, string>(), new Lib.Plain<int, string>(), new Lib.Made<int, string>() },
                            TextInt = { new Lib.Classy<string, int>() },
                            IntInt = { new Lib.Valued<int, int>(), new Lib.Plain<int, int>(), new Lib.Made<int, int>(), new Lib.Sorted<int, int>(), new Lib.Wider<int, int>() },
                            TextText = { new Lib.Classy<string, string>(), new Lib.Sorted<string, string>(), new Lib.Wider<string, string>() },
                            PointInt = { new Lib.Valued<Lib.Point, int>(), new Lib.Made<Lib.Point, int>() },
                            ArrayInt = { new Lib.Classy<int[], int>() },
                            ShapeInt = { new Lib.Classy<Lib.Shape, int>(), new Lib.Shaped<Lib.Shape, int>() },
                            SquareInt = { new Lib.Made<Lib.Square, int>(), new Lib.Classy<Lib.Square, int>(), new Lib.Shaped<Lib.Square, int>() },
                            ListInt = { new Lib.Made<List<int>, int>(), new Lib.Classy<List<int>, int>() },
                            NullableInt = { new Lib.Made<int?, int>() },
                            LockedInt = { new Lib.Classy<Lib.Locked, int>() },
                            TextObject = { new Lib.Classy<string, object>(), new Lib.Wider<string, object>() },
                            ObjectText = { new Lib.Made<object, string>(), new Lib.Classy<object, string>() },
                            IntObject = { new Lib.Valued<int, object>(), new Lib.Plain<int, object>(), new Lib.Made<int, object>(), new Lib.Wider<int, object>() },
                            IntLong = { new Lib.Valued<int, long>(), new Lib.Plain<int, long>(), new Lib.Made<int, long>() },
                            RowsInt = { new Lib.Made<List<int[]>, int>(), new Lib.Classy<List<int[]>, int>(), new Lib.Rows<List<int[]>, int>() },
                        };
                        var generated = Thrown(() => XmlSerializer.Serialize(value, new AppXmlContext(Options()).Drawing));
                        var reflected = Thrown(() => XmlSerializer.Serialize(value, Options()));
                        var read = Thrown(() => Show(XmlSerializer.Deserialize(document, new AppXmlContext(Options()).Drawing)!));
                        var readReflected = Thrown(() => Show(XmlSerializer.Deserialize<Drawing>(document, Options())!));
                        var refusedByContext = Thrown(() => Show(XmlSerializer.Deserialize(refused, new AppXmlContext(Options()).Drawing)!));
                        var refusedByReflection = Thrown(() => Show(XmlSerializer.Deserialize<Drawing>(refused, Options())!));
                        return string.Join("\n", Same(generated, reflected), Same(read, readReflected), Same(refusedByContext, refusedByReflection));
                    }
                }
                """).Should().Be(
#if NET11_0_OR_GREATER
                    "<Drawing><IntText><Valued/><Plain/><Made/></IntText><TextInt><Classy/></TextInt><IntInt><Valued/><Plain/><Made/><Sorted/><Wider/></IntInt>"
                    + "<TextText><Classy/><Sorted/><Wider/></TextText><PointInt><Valued/><Made/></PointInt><ArrayInt><Classy/></ArrayInt><ShapeInt><Classy/><Shaped/></ShapeInt>"
                    + "<SquareInt><Made/><Classy/><Shaped/></SquareInt><ListInt><Made/><Classy/></ListInt><NullableInt><Made/></NullableInt><LockedInt><Classy/></LockedInt>"
                    + "<TextObject><Classy/><Wider/></TextObject><ObjectText><Made/><Classy/></ObjectText><IntObject><Valued/><Plain/><Made/><Wider/></IntObject>"
                    + "<IntLong><Valued/><Plain/><Made/></IntLong><RowsInt><Made/><Classy/><Rows/></RowsInt></Drawing>\n"
                    + "[Valued<Int32,String> Plain<Int32,String> Made<Int32,String>] [Classy<String,Int32>] [Valued<Int32,Int32> Plain<Int32,Int32> Made<Int32,Int32> Sorted<Int32,Int32> Wider<Int32,Int32>] "
                    + "[Classy<String,String> Sorted<String,String> Wider<String,String>] [Valued<Point,Int32> Made<Point,Int32>] [Classy<Int32[],Int32>] [Classy<Shape,Int32> Shaped<Shape,Int32>] "
                    + "[Made<Square,Int32> Classy<Square,Int32> Shaped<Square,Int32>] [Made<List<Int32>,Int32> Classy<List<Int32>,Int32>] [Made<Nullable<Int32>,Int32>] [Classy<Locked,Int32>] "
                    + "[Classy<String,Object> Wider<String,Object>] [Made<Object,String> Classy<Object,String>] [Valued<Int32,Object> Plain<Int32,Object> Made<Int32,Object> Wider<Int32,Object>] "
                    + "[Valued<Int32,Int64> Plain<Int32,Int64> Made<Int32,Int64>] [Made<List<Int32[]>,Int32> Classy<List<Int32[]>,Int32> Rows<List<Int32[]>,Int32>]\n"
                    + "XmlException: The type 'Lib.Pick`2[Lib.Point,System.Int32]' is abstract or an interface, so the element must identify one of its derived types. "
                    + "Path: /Drawing/PointInt/PickOfPointInt32[0] | LineNumber: 1 | BytePositionInLine: 28.");
#else
                    // Before .NET 11 no derived type of a closed type is inferred, and a closed class is abstract.
                    "NotSupportedException: The type 'Lib.Pick`2[System.Int32,System.String]' is not supported.\n" +
                    "NotSupportedException: The type 'Lib.Pick`2[System.Int32,System.String]' is not supported.\n" +
                    "NotSupportedException: The type 'Lib.Pick`2[System.Int32,System.String]' is not supported.");
#endif
        }

        [TestMethod]
        public void GenericDerivedTypes_WhoseConstraintTheArgumentsBreak_AreNotNamedByTheGeneratedContext_OnEveryHost()
        {
            // Naming a type whose arguments break its constraints is an error in C#, so the context names only the
            // derived types the arguments satisfy.
            var (_, diagnostics, generated) = GeneratorTestHost.RunOnNet11("#nullable enable\n" + Usings + ConstrainedClosedTypes);

            diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            generated.SelectMany(tree => tree.ToString().Split('\n'))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("XmlMetadataServices.RegisterClosedDerivedType<", System.StringComparison.Ordinal))
                .Select(line => line["XmlMetadataServices.RegisterClosedDerivedType<".Length..^">();".Length].Replace("global::", "", System.StringComparison.Ordinal))
                .Order(System.StringComparer.Ordinal)
                .Should().Equal(
                    "Lib.Pick<Lib.Locked, int>, Lib.Classy<Lib.Locked, int>",
                    "Lib.Pick<Lib.Point, int>, Lib.Made<Lib.Point, int>",
                    "Lib.Pick<Lib.Point, int>, Lib.Valued<Lib.Point, int>",
                    "Lib.Pick<Lib.Shape, int>, Lib.Classy<Lib.Shape, int>",
                    "Lib.Pick<Lib.Shape, int>, Lib.Shaped<Lib.Shape, int>",
                    "Lib.Pick<Lib.Square, int>, Lib.Classy<Lib.Square, int>",
                    "Lib.Pick<Lib.Square, int>, Lib.Made<Lib.Square, int>",
                    "Lib.Pick<Lib.Square, int>, Lib.Shaped<Lib.Square, int>",
                    "Lib.Pick<System.Collections.Generic.List<int>, int>, Lib.Classy<System.Collections.Generic.List<int>, int>",
                    "Lib.Pick<System.Collections.Generic.List<int>, int>, Lib.Made<System.Collections.Generic.List<int>, int>",
                    "Lib.Pick<System.Collections.Generic.List<int[]>, int>, Lib.Classy<System.Collections.Generic.List<int[]>, int>",
                    "Lib.Pick<System.Collections.Generic.List<int[]>, int>, Lib.Made<System.Collections.Generic.List<int[]>, int>",
                    "Lib.Pick<System.Collections.Generic.List<int[]>, int>, Lib.Rows<System.Collections.Generic.List<int[]>, int>",
                    "Lib.Pick<int, int>, Lib.Made<int, int>",
                    "Lib.Pick<int, int>, Lib.Plain<int, int>",
                    "Lib.Pick<int, int>, Lib.Sorted<int, int>",
                    "Lib.Pick<int, int>, Lib.Valued<int, int>",
                    "Lib.Pick<int, int>, Lib.Wider<int, int>",
                    "Lib.Pick<int, long>, Lib.Made<int, long>",
                    "Lib.Pick<int, long>, Lib.Plain<int, long>",
                    "Lib.Pick<int, long>, Lib.Valued<int, long>",
                    "Lib.Pick<int, object>, Lib.Made<int, object>",
                    "Lib.Pick<int, object>, Lib.Plain<int, object>",
                    "Lib.Pick<int, object>, Lib.Valued<int, object>",
                    "Lib.Pick<int, object>, Lib.Wider<int, object>",
                    "Lib.Pick<int, string>, Lib.Made<int, string>",
                    "Lib.Pick<int, string>, Lib.Plain<int, string>",
                    "Lib.Pick<int, string>, Lib.Valued<int, string>",
                    "Lib.Pick<int?, int>, Lib.Made<int?, int>",
                    "Lib.Pick<int[], int>, Lib.Classy<int[], int>",
                    "Lib.Pick<object, string>, Lib.Classy<object, string>",
                    "Lib.Pick<object, string>, Lib.Made<object, string>",
                    "Lib.Pick<string, int>, Lib.Classy<string, int>",
                    "Lib.Pick<string, object>, Lib.Classy<string, object>",
                    "Lib.Pick<string, object>, Lib.Wider<string, object>",
                    "Lib.Pick<string, string>, Lib.Classy<string, string>",
                    "Lib.Pick<string, string>, Lib.Sorted<string, string>",
                    "Lib.Pick<string, string>, Lib.Wider<string, string>");
        }

        [TestMethod]
        public void ClosedTypesOfAReferencedAssembly_AreInferredByAGeneratedContext_FromTheirIsClosedTypeAttribute()
        {
            // In another assembly the closed modifier is gone: the compiler has written IsClosedTypeAttribute, which
            // lists the derived types, a generic one without its type arguments.
            var library = CSharpCompilation.Create(
                "ClosedShapes",
                [CSharpSyntaxTree.ParseText("using System;\n" + ClosedTypes + """
                    namespace Lib
                    {
                        public closed class Shape
                        {
                        }

                        public sealed class Circle : Shape
                        {
                            public int Radius { get; set; }
                        }

                        public closed class Polygon : Shape
                        {
                            public int Sides { get; set; }
                        }

                        public sealed class Square : Polygon
                        {
                        }

                        public closed class Box<T>
                        {
                        }

                        public sealed class Full<T> : Box<T>
                        {
                            public T? Item { get; set; }
                        }
                    }
                    """, new CSharpParseOptions(LanguageVersion.Preview))],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
            using var libraryImage = new System.IO.MemoryStream();
            library.Emit(libraryImage).Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();

            var (compilation, diagnostics, _) = GeneratorTestHost.Run(
                "#nullable enable\n" + Usings + """
                public sealed class Drawing
                {
                    [XmlArray]
                    public List<Lib.Shape> Shapes { get; set; } = new();

                    [XmlArray]
                    public List<Lib.Box<int>> Boxes { get; set; } = new();
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Thrown(Func<string> action)
                    {
                        try
                        {
                            return action();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name + ": " + ex.Message;
                        }
                    }

                    public static string Run()
                    {
                        const string document = "<Drawing><Shapes><Circle><Radius>1</Radius></Circle><Square><Sides>4</Sides></Square></Shapes><Boxes><Full><Item>5</Item></Full></Boxes></Drawing>";
                        var value = new Drawing { Shapes = { new Lib.Circle { Radius = 1 }, new Lib.Square { Sides = 4 } }, Boxes = { new Lib.Full<int> { Item = 5 } } };
                        var context = new AppXmlContext(new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true });
                        var generated = Thrown(() => XmlSerializer.Serialize(value, context.Drawing));
                        var reflected = Thrown(() => XmlSerializer.Serialize(value, new XmlSerializerOptions { InferClosedTypePolymorphism = true, OmitXmlDeclaration = true }));
                        var read = Thrown(() =>
                        {
                            var drawing = XmlSerializer.Deserialize(document, context.Drawing)!;
                            return drawing.Shapes[0].GetType().Name + "," + drawing.Shapes[1].GetType().Name + "," + drawing.Boxes[0].GetType().Name + "," + ((Lib.Full<int>)drawing.Boxes[0]).Item;
                        });
                        return (generated == reflected ? generated : generated + " <> reflection: " + reflected) + "|" + read;
                    }
                }
                """,
                [],
                null,
                interceptors: true,
                [MetadataReference.CreateFromImage(libraryImage.ToArray())]);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();
            using var image = new System.IO.MemoryStream();
            compilation.Emit(image).Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();
            var loadContext = new System.Runtime.Loader.AssemblyLoadContext("ClosedShapes", isCollectible: true);
            try
            {
                libraryImage.Position = 0;
                loadContext.LoadFromStream(libraryImage);
                image.Position = 0;
                var assembly = loadContext.LoadFromStream(image);
                ((string)assembly.GetType("Use")!.GetMethod("Run")!.Invoke(null, null)!).Should().Be(
#if NET11_0_OR_GREATER
                    "<Drawing><Shapes><Circle><Radius>1</Radius></Circle><Square><Sides>4</Sides></Square></Shapes><Boxes><Full><Item>5</Item></Full></Boxes></Drawing>"
                    + "|Circle,Square,Full`1,5");
#else
                    // Before .NET 11 no derived type of a closed type is inferred, and a closed class is abstract.
                    "NotSupportedException: The type 'Lib.Shape' is not supported.|NotSupportedException: The type 'Lib.Shape' is not supported.");
#endif
            }
            finally
            {
                loadContext.Unload();
            }
        }

        [TestMethod]
        public void ExceptionPaths_AreTheSameFromAGeneratedContext()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                public sealed class Line
                {
                    public string? Label { get; set; }

                    public int Qty { get; set; }

                    [XmlAttribute]
                    public int Row { get; set; }
                }

                public sealed class Order
                {
                    public Dictionary<string, int> Counts { get; set; } = new();

                    public List<Line> Extras { get; set; } = new();

                    [XmlAttribute]
                    public int Id { get; set; }

                    [XmlArray]
                    public List<Line> Lines { get; set; } = new();
                }

                [XmlSourceGenerationOptions(OmitXmlDeclaration = true)]
                [XmlSerializable<Order>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                // In this mode there is no write fast path, so the engine writes from the metadata.
                [XmlSourceGenerationOptions(OmitXmlDeclaration = true, GenerationMode = XmlSourceGenerationMode.Metadata)]
                [XmlSerializable<Order>]
                internal partial class MetadataXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static string Describe(Action action)
                    {
                        try
                        {
                            action();
                        }
                        catch (XmlException ex)
                        {
                            return ex.Path + "|" + ex.LineNumber + ":" + ex.LinePosition + "|" + ex.Message;
                        }

                        return "nothing was thrown";
                    }

                    private static string Read(string xml)
                    {
                        var generated = Describe(() => XmlSerializer.Deserialize(xml, AppXmlContext.Default.Order));
                        var reflected = Describe(() => XmlSerializer.Deserialize<Order>(xml, new XmlSerializerOptions { OmitXmlDeclaration = true }));
                        return generated == reflected ? generated : generated + " <> reflection: " + reflected;
                    }

                    private static string Write(Order order)
                    {
                        var fast = Describe(() => XmlSerializer.Serialize(order, AppXmlContext.Default.Order));
                        var metadata = Describe(() => XmlSerializer.Serialize(order, MetadataXmlContext.Default.Order));
                        var reflected = Describe(() => XmlSerializer.Serialize(order, new XmlSerializerOptions { OmitXmlDeclaration = true }));
                        return fast == reflected && metadata == reflected ? fast : fast + " <> metadata: " + metadata + " <> reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            Read("<Order Id=\"x\"/>"),
                            Read("<Order><Lines><Line><Qty>1</Qty></Line><Line Row=\"x\"/></Lines></Order>"),
                            Read("<Order><Extras><Qty>1</Qty></Extras><Extras><Qty>x</Qty></Extras></Order>"),
                            Read("<Order><Counts><a>1</a><b>x</b></Counts></Order>"),
                            Write(new Order { Lines = { new Line { Label = "ok" }, new Line { Label = "a\0b" } } }));
                    }
                }
                """).Should().Be(
                    "/Order/@Id|1:16|The value is not a valid integer. Path: /Order/@Id | LineNumber: 1 | BytePositionInLine: 16.\n" +
                    "/Order/Lines/Line[1]/@Row|1:55|The value is not a valid integer. Path: /Order/Lines/Line[1]/@Row | LineNumber: 1 | BytePositionInLine: 55.\n" +
                    "/Order/Extras[1]/Qty|1:57|The value is not a valid integer. Path: /Order/Extras[1]/Qty | LineNumber: 1 | BytePositionInLine: 57.\n" +
                    "/Order/Counts/b|1:32|The value is not a valid integer. Path: /Order/Counts/b | LineNumber: 1 | BytePositionInLine: 32.\n" +
                    "/Order/Lines/Line|:|Illegal character in XML value. Path: /Order/Lines/Line.");
        }

        [TestMethod]
        public void NamesAreMatchedWithoutCase_WhenTheOptionsAskForIt()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + Item + """
                public static class Use
                {
                    public static string Run()
                    {
                        const string Document = "<ITEM code=\"c\"><name>n</name><COUNT>4</COUNT></ITEM>";
                        var loose = new XmlSerializerOptions { PropertyNameCaseInsensitive = true };
                        var read = XmlSerializer.Deserialize(Document, new AppXmlContext(loose).Item)!;
                        var reflected = XmlSerializer.Deserialize<Item>(Document, new XmlSerializerOptions { PropertyNameCaseInsensitive = true })!;
                        var exact = XmlSerializer.Deserialize("<Item code=\"c\"><name>n</name><Count>4</Count></Item>", new AppXmlContext(new XmlSerializerOptions()).Item)!;
                        return read.Code + "," + read.Name + "," + read.Count + "|" + reflected.Code + "," + reflected.Name + "," + reflected.Count + "|" + (exact.Code ?? "null") + "," + (exact.Name ?? "null") + "," + exact.Count;
                    }
                }
                """).Should().Be("c,n,4|c,n,4|null,null,4");
        }

        [TestMethod]
        public void NumbersThatAreNotFinite_AreRefusedWhenNumberHandlingIsStrict()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + Item + """
                public static class Use
                {
                    public static string Run()
                    {
                        static string Show(Item item) => item.Ratio.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        return string.Join("\n",
                            Both.Write(new Item { Name = "n", Limit = 1, Always = "a", Ratio = double.NaN }, o => new AppXmlContext(o).Item, Show),
                            Both.Write(new Item { Name = "n", Limit = 1, Always = "a", Ratio = double.NaN }, o => new AppXmlContext(o).Item, Show, o => o.NumberHandling = XmlNumberHandling.Strict),
                            Both.Write(new Item { Name = "n", Limit = 1, Always = "a", Ratio = 2 }, o => new AppXmlContext(o).Item, Show, o => o.NumberHandling = XmlNumberHandling.Strict));
                    }
                }
                """ + Compare).Should().Be(
                "<Item><Name>n</Name><Count>0</Count><Limit>1</Limit><Ratio>NaN</Ratio><Always>a</Always></Item>\nsame\nNaN\nNaN\n" +
                "XmlException: Named floating-point literals are not allowed when NumberHandling is Strict. Path: /Item.\n" +
                "<Item><Name>n</Name><Count>0</Count><Limit>1</Limit><Ratio>2</Ratio><Always>a</Always></Item>\nsame\n2\n2");
        }

        [TestMethod]
        public void NullableAnnotations_AreRespectedAsTheReflectionResolverRespectsThem()
        {
            XmlSerializerGeneratorTests.RunGenerated("#nullable enable\n" + Usings + """
                using System.Diagnostics.CodeAnalysis;

                public class Base<T> where T : class
                {
                    public T Kept { get; set; } = default!;
                }

                public sealed class Note : Base<string>
                {
                    public Note()
                    {
                        Kept = "k";
                    }

                    [XmlAttribute]
                    public string Code { get; set; } = "c";

                    public string Name { get; set; } = "n";

                    public string? Maybe { get; set; } = "m";

                    [XmlArray]
                    public List<string> Tags { get; set; } = new();

                    [AllowNull]
                    public string Allowed { get; set; } = "a";

                    [DisallowNull]
                    public string? Disallowed { get; set; } = "d";

                    [MaybeNull]
                    public string Possibly { get; set; } = "p";

                    [NotNull]
                    public string? Certain { get; set; } = "c";

                    [DisallowNull]
                    public int? Limit { get; set; } = 1;

                    [XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull)]
                    public string Skipped { get; set; } = "s";
                }

                public sealed record Pair(string Name, string? Maybe);

                public sealed class Box<T>
                {
                    public T Value { get; set; } = default!;
                }

                public sealed class Hard<T> where T : notnull
                {
                    public T Value { get; set; } = default!;
                }

                public sealed class Bound<T> where T : IComparable
                {
                    public T Value { get; set; } = default!;
                }

                [XmlSerializable<Note>]
                [XmlSerializable<Pair>]
                [XmlSerializable<Box<string>>(TypeInfoPropertyName = "Box")]
                [XmlSerializable<Hard<string>>(TypeInfoPropertyName = "Hard")]
                [XmlSerializable<Bound<string>>(TypeInfoPropertyName = "Bound")]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(RespectNullableAnnotations = true)]
                [XmlSerializable<Pair>]
                internal partial class SeededContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>";

                    // Runs the same work through a generated context and through the reflection resolver, each with
                    // its own options, and reports one result when they agree.
                    private static string Same(Func<XmlSerializerOptions, string> generated, Func<XmlSerializerOptions, string> reflected, Action<XmlSerializerOptions>? configure = null)
                    {
                        static string Run(Func<XmlSerializerOptions, string> work, Action<XmlSerializerOptions>? configure)
                        {
                            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, RespectNullableAnnotations = true };
                            configure?.Invoke(options);
                            try
                            {
                                return work(options);
                            }
                            catch (Exception ex)
                            {
                                return ex.GetType().Name + ": " + ex.Message;
                            }
                        }

                        var fromContext = Run(generated, configure);
                        var fromReflection = Run(reflected, configure);
                        return fromContext == fromReflection ? fromContext : fromContext + " <> reflection: " + fromReflection;
                    }

                    private static string ReadNote(string member, Action<XmlSerializerOptions>? configure = null)
                    {
                        var xml = "<Note><" + member + Nil + "</Note>";
                        return Same(
                            o => XmlSerializer.Deserialize(xml, new AppXmlContext(o).Note) is null ? "null" : "read",
                            o => XmlSerializer.Deserialize(xml, typeof(Note), o) is null ? "null" : "read",
                            configure);
                    }

                    private static string WriteNote(Note note, Action<XmlSerializerOptions>? configure = null)
                    {
                        return Same(o => XmlSerializer.Serialize(note, new AppXmlContext(o).Note), o => XmlSerializer.Serialize(note, typeof(Note), o), configure);
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            ReadNote("Name"),
                            ReadNote("Kept"),
                            ReadNote("Maybe"),
                            ReadNote("Tags"),
                            ReadNote("Allowed"),
                            ReadNote("Disallowed"),
                            ReadNote("Possibly"),
                            ReadNote("Certain"),
                            ReadNote("Limit"),
                            ReadNote("Name", o => o.RespectNullableAnnotations = false),
                            Same(
                                o => XmlSerializer.Deserialize("<Pair><Name" + Nil + "<Maybe" + Nil + "</Pair>", new AppXmlContext(o).Pair)!.ToString(),
                                o => XmlSerializer.Deserialize("<Pair><Name" + Nil + "<Maybe" + Nil + "</Pair>", typeof(Pair), o)!.ToString()!),
                            Same(
                                o => XmlSerializer.Deserialize("<Pair><Name>n</Name><Maybe" + Nil + "</Pair>", new AppXmlContext(o).Pair)!.ToString(),
                                o => XmlSerializer.Deserialize("<Pair><Name>n</Name><Maybe" + Nil + "</Pair>", typeof(Pair), o)!.ToString()!),
                            Same(
                                o => XmlSerializer.Deserialize("<BoxOfString><Value" + Nil + "</BoxOfString>", new AppXmlContext(o).Box)!.Value ?? "null",
                                o => ((Box<string>)XmlSerializer.Deserialize("<BoxOfString><Value" + Nil + "</BoxOfString>", typeof(Box<string>), o)!).Value ?? "null"),
                            Same(
                                o => XmlSerializer.Deserialize("<HardOfString><Value" + Nil + "</HardOfString>", new AppXmlContext(o).Hard)!.Value ?? "null",
                                o => ((Hard<string>)XmlSerializer.Deserialize("<HardOfString><Value" + Nil + "</HardOfString>", typeof(Hard<string>), o)!).Value ?? "null"),
                            Same(
                                o => XmlSerializer.Deserialize("<BoundOfString><Value" + Nil + "</BoundOfString>", new AppXmlContext(o).Bound)!.Value ?? "null",
                                o => ((Bound<string>)XmlSerializer.Deserialize("<BoundOfString><Value" + Nil + "</BoundOfString>", typeof(Bound<string>), o)!).Value ?? "null"),
                            WriteNote(new Note { Name = null! }),
                            WriteNote(new Note { Kept = null! }),
                            WriteNote(new Note { Code = null! }),
                            WriteNote(new Note { Tags = null! }),
                            WriteNote(new Note { Allowed = null }),
                            WriteNote(new Note { Certain = null }),
                            WriteNote(new Note { Maybe = null, Possibly = null!, Disallowed = null!, Limit = null, Skipped = null! }),
                            WriteNote(new Note { Name = null!, Kept = null!, Code = null!, Tags = null!, Allowed = null, Certain = null }, o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull),
                            WriteNote(new Note { Name = null! }, o => o.RespectNullableAnnotations = false),
                            SeededContext.Default.Options.RespectNullableAnnotations.ToString(),
                            Same(
                                o => XmlSerializer.Deserialize("<Pair><Name" + Nil + "<Maybe>m</Maybe></Pair>", SeededContext.Default.Pair)!.ToString(),
                                o => XmlSerializer.Deserialize("<Pair><Name" + Nil + "<Maybe>m</Maybe></Pair>", typeof(Pair), o)!.ToString()!));
                    }
                }
                """).Should().Be(string.Join("\n",
                Setting("Name", "Note") + " Path: /Note/Name | LineNumber: 1 | BytePositionInLine: 83.",
                Setting("Kept", "Base`1[System.String]") + " Path: /Note/Kept | LineNumber: 1 | BytePositionInLine: 83.",
                "read",
                Setting("Tags", "Note") + " Path: /Note/Tags | LineNumber: 1 | BytePositionInLine: 83.",
                "read",
                Setting("Disallowed", "Note") + " Path: /Note/Disallowed | LineNumber: 1 | BytePositionInLine: 89.",
                Setting("Possibly", "Note") + " Path: /Note/Possibly | LineNumber: 1 | BytePositionInLine: 87.",
                "read",
                Setting("Limit", "Note") + " Path: /Note/Limit | LineNumber: 1 | BytePositionInLine: 84.",
                "read",
                "XmlException: The constructor parameter 'Name' on type 'Pair' doesn't allow null values. Consider updating its nullability annotation. Path: /Pair/Name | LineNumber: 1 | BytePositionInLine: 83.",
                "Pair { Name = n, Maybe =  }",
                "null",
                Setting("Value", "Hard`1[System.String]") + " Path: /HardOfString/Value | LineNumber: 1 | BytePositionInLine: 92.",
                "null",
                Getting("Name", "Note") + " Path: /Note.",
                Getting("Kept", "Base`1[System.String]") + " Path: /Note.",
                Getting("Code", "Note") + " Path: /Note.",
                Getting("Tags", "Note") + " Path: /Note.",
                Getting("Allowed", "Note") + " Path: /Note.",
                Getting("Certain", "Note") + " Path: /Note.",
                "<Note Code=\"c\"><Kept>k</Kept><Name>n</Name><Maybe " + Nil + "/><Tags/><Allowed>a</Allowed><Disallowed " + Nil + "/><Possibly " + Nil + "/><Certain>c</Certain><Limit " + Nil + "/></Note>",
                "<Note><Maybe>m</Maybe><Disallowed>d</Disallowed><Possibly>p</Possibly><Limit>1</Limit><Skipped>s</Skipped></Note>",
                "<Note Code=\"c\"><Kept>k</Kept><Name " + Nil + "/><Maybe>m</Maybe><Tags/><Allowed>a</Allowed><Disallowed>d</Disallowed><Possibly>p</Possibly><Certain>c</Certain><Limit>1</Limit><Skipped>s</Skipped></Note>",
                "True",
                "XmlException: The constructor parameter 'Name' on type 'Pair' doesn't allow null values. Consider updating its nullability annotation. Path: /Pair/Name | LineNumber: 1 | BytePositionInLine: 83."));

            static string Getting(string member, string type) => "XmlException: The property or field '" + member + "' on type '" + type + "' doesn't allow getting null values. Consider updating its nullability annotation.";
            static string Setting(string member, string type) => "XmlException: The property or field '" + member + "' on type '" + type + "' doesn't allow setting null values. Consider updating its nullability annotation.";
        }

        [TestMethod]
        public void TypeWithItsOwnConverter_IsReadAndWrittenByIt()
        {
            XmlSerializerGeneratorTests.RunGenerated(Usings + """
                [XmlConverter<TemperatureConverter>]
                public readonly record struct Temperature(int Degrees);

                public sealed class TemperatureConverter : XmlConverter<Temperature>
                {
                    public override Temperature Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
                    {
                        var value = default(Temperature);
                        while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
                        {
                            value = ReadLexical(reader.ValueSpan, options);
                        }

                        return value;
                    }

                    public override Temperature ReadAsAttribute(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options) => ReadLexical(reader.ValueSpan, options);

                    public override Temperature ReadLexical(ReadOnlySpan<byte> utf8, XmlSerializerOptions options)
                    {
                        return new Temperature(int.Parse(System.Text.Encoding.UTF8.GetString(utf8).TrimEnd('C')));
                    }

                    public override void Write(Utf8XmlWriter writer, Temperature value, XmlSerializerOptions options) => writer.WriteStringValue(value.Degrees + "C");

                    public override void WriteAsAttribute(Utf8XmlWriter writer, XmlName name, Temperature value, XmlSerializerOptions options)
                    {
                        writer.WriteStartAttribute(name.LocalName);
                        Write(writer, value, options);
                        writer.WriteEndAttribute();
                    }
                }

                public sealed class Reading
                {
                    [XmlAttribute]
                    public Temperature Low { get; set; }

                    [XmlAttribute]
                    public Temperature? High { get; set; }

                    [XmlText]
                    public Temperature Now { get; set; }
                }

                public sealed class Log
                {
                    public Temperature Peak { get; set; }

                    public List<Temperature> All { get; set; } = new();
                }

                [XmlSerializable<Reading>]
                [XmlSerializable<Log>]
                [XmlSerializable<Temperature>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    public static string Run()
                    {
                        return string.Join("\n",
                            Both.Write(new Reading { Low = new Temperature(1), High = new Temperature(9), Now = new Temperature(5) }, o => new AppXmlContext(o).Reading, r => r.Low + "," + r.High + "," + r.Now),
                            Both.Write(new Log { Peak = new Temperature(7), All = { new Temperature(2), new Temperature(3) } }, o => new AppXmlContext(o).Log, l => l.Peak + "," + l.All.Count),
                            Both.Write(new Temperature(4), o => new AppXmlContext(o).Temperature, t => t.ToString()));
                    }
                }
                """ + Compare).Should().Be(
                "<Reading Low=\"1C\" High=\"9C\">5C</Reading>\nsame\nTemperature { Degrees = 1 },Temperature { Degrees = 9 },Temperature { Degrees = 5 }\nTemperature { Degrees = 1 },Temperature { Degrees = 9 },Temperature { Degrees = 5 }\n" +
                "<Log><Peak>7C</Peak><All>2C</All><All>3C</All></Log>\nsame\nTemperature { Degrees = 7 },2\nTemperature { Degrees = 7 },2\n" +
                "<Temperature>4C</Temperature>\nsame\nTemperature { Degrees = 4 }\nTemperature { Degrees = 4 }");
        }

        #endregion

    }

}
