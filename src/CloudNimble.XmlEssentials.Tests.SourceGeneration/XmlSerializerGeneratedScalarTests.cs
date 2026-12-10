using System;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The write fast path writes each scalar type it has a writer call for as the reflection resolver writes it: as
    /// an attribute, an element, a nullable element, the text of an element, and the items of a collection with and
    /// without a wrapper. Each test compiles a program with the generator and runs it.
    /// </summary>
    /// <remarks>
    /// Every row writes three values of one type: the first as the attribute, the second as the element and the
    /// text, the third as the nullable element, and all three as the items of each collection. A second value leaves
    /// the nullable element and the collections null.
    /// </remarks>
    [TestClass]
    public class XmlSerializerGeneratedScalarTests
    {

        #region Fields

        /// <summary>
        /// The program, with <c>TYPE</c> replaced by the scalar type and <c>VALUES</c> by the C# expressions of its values.
        /// </summary>
        private const string Program = """
            public sealed class Holder
            {
                [XmlAttribute]
                public TYPE A { get; set; }

                public TYPE E { get; set; }

                public TYPE? N { get; set; }

                public List<TYPE>? L { get; set; }

                [XmlArray]
                public List<TYPE>? W { get; set; }
            }

            public sealed class Texted
            {
                [XmlAttribute]
                public TYPE A { get; set; }

                [XmlText]
                public TYPE V { get; set; }
            }

            [XmlSerializable<Holder>]
            [XmlSerializable<Texted>]
            internal partial class AppXmlContext : XmlSerializerContext
            {
            }

            [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
            [XmlSerializable<Holder>]
            [XmlSerializable<Texted>]
            internal partial class FastXmlContext : XmlSerializerContext
            {
            }

            public static class Use
            {
                private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                private static string F(object? value) => value switch
                {
                    null => "null",
                    DateTime time => time.ToString("O", CultureInfo.InvariantCulture) + " " + time.Kind,
                    DateTimeOffset or DateOnly or TimeOnly => ((IFormattable)value).ToString("O", CultureInfo.InvariantCulture),
                    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                    _ => "'" + value + "'",
                };

                private static string L<T>(List<T>? items) => items is null ? "null" : string.Join(",", items.Select(item => F(item)));

                public static string Run()
                {
                    TYPE[] v = [VALUES];
                    static string Show(Holder h) => F(h.A) + "|" + F(h.E) + "|" + F(h.N) + "|" + L(h.L) + "|" + L(h.W);
                    return string.Join("\n",
                        Both.Write(new Holder { A = v[0], E = v[1], N = v[2], L = [.. v], W = [.. v] }, new AppXmlContext(Plain()).Holder, new FastXmlContext(Plain()).Holder, Plain(), Show),
                        Both.Write(new Holder { A = v[0], E = v[1] }, new AppXmlContext(Plain()).Holder, new FastXmlContext(Plain()).Holder, Plain(), Show),
                        Both.Write(new Texted { A = v[0], V = v[1] }, new AppXmlContext(Plain()).Texted, new FastXmlContext(Plain()).Texted, Plain(), t => F(t.A) + "|" + F(t.V)));
                }
            }

            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void DateTime_AtItsMaximum_IsWrittenByTheFastPathAsTheReflectionResolverWritesIt_AndReadBack()
        {
            Run("DateTime", "DateTime.MaxValue, DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc), new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Unspecified).AddTicks(10)")
                .Should().Be(Expected(["9999-12-31T23:59:59.9999999", "9999-12-31T23:59:59.9999999Z", "2026-03-14T09:30:00.000001"], "dateTime",
                    ["9999-12-31T23:59:59.9999999 Unspecified", "9999-12-31T23:59:59.9999999Z Utc", "2026-03-14T09:30:00.0000010 Unspecified"]));
        }

        [TestMethod]
        public void DateTime_OfEveryKind_IsWrittenByTheFastPathAsTheReflectionResolverWritesIt_AndReadBack()
        {
            // A local time is written with the offset of the machine, so the expected form is worked out here. A zero
            // offset reads back as UTC, as Z does; any other offset reads back as the same local time.
            var local = new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Local).AddTicks(1234567);
            var offset = TimeZoneInfo.Local.GetUtcOffset(local);
            var localText = "2026-03-14T09:30:00.1234567" + (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString("hh\\:mm", CultureInfo.InvariantCulture);
            var localRead = offset == TimeSpan.Zero ? "2026-03-14T09:30:00.1234567Z Utc" : localText + " Local";
            Run("DateTime", "DateTime.MinValue, new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc).AddTicks(1234567), new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Local).AddTicks(1234567)")
                .Should().Be(Expected(["0001-01-01T00:00:00", "2026-03-14T09:30:00.1234567Z", localText], "dateTime",
                    ["0001-01-01T00:00:00.0000000 Unspecified", "2026-03-14T09:30:00.1234567Z Utc", localRead]));
        }

        [TestMethod]
        [DataRow("bool", "false, true, true", "false;true;true", "boolean", "'False';'True';'True'")]
        [DataRow("byte", "byte.MinValue, byte.MaxValue, 7", "0;255;7", "unsignedByte", null)]
        [DataRow("sbyte", "sbyte.MinValue, sbyte.MaxValue, -1", "-128;127;-1", "byte", null)]
        [DataRow("short", "short.MinValue, short.MaxValue, -1", "-32768;32767;-1", "short", null)]
        [DataRow("ushort", "ushort.MinValue, ushort.MaxValue, 32768", "0;65535;32768", "unsignedShort", null)]
        [DataRow("int", "int.MinValue, int.MaxValue, -1", "-2147483648;2147483647;-1", "int", null)]
        [DataRow("uint", "uint.MinValue, uint.MaxValue, 2147483648", "0;4294967295;2147483648", "unsignedInt", null)]
        [DataRow("long", "long.MinValue, long.MaxValue, -1", "-9223372036854775808;9223372036854775807;-1", "long", null)]
        [DataRow("ulong", "ulong.MinValue, ulong.MaxValue, 9223372036854775808", "0;18446744073709551615;9223372036854775808", "unsignedLong", null)]
        [DataRow("float", "float.MinValue, float.MaxValue, -1.5f", "-3.4028235E+38;3.4028235E+38;-1.5", "float", null)]
        [DataRow("float", "float.NaN, float.PositiveInfinity, float.NegativeInfinity", "NaN;INF;-INF", "float", "NaN;Infinity;-Infinity")]
        [DataRow("double", "double.MinValue, double.Epsilon, -0.1", "-1.7976931348623157E+308;5E-324;-0.1", "double", null)]
        [DataRow("double", "double.NaN, double.PositiveInfinity, -0.0", "NaN;INF;-0", "double", "NaN;Infinity;-0")]
        [DataRow("decimal", "decimal.MinValue, decimal.MaxValue, 0.10m", "-79228162514264337593543950335;79228162514264337593543950335;0.10", "decimal", null)]
        [DataRow("DateTimeOffset", "DateTimeOffset.MinValue, DateTimeOffset.MaxValue, new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.FromMinutes(330)).AddTicks(1234567)",
            "0001-01-01T00:00:00+00:00;9999-12-31T23:59:59.9999999+00:00;2026-03-14T09:30:00.1234567+05:30", "dateTimeOffset",
            "0001-01-01T00:00:00.0000000+00:00;9999-12-31T23:59:59.9999999+00:00;2026-03-14T09:30:00.1234567+05:30")]
        [DataRow("DateOnly", "DateOnly.MinValue, DateOnly.MaxValue, new DateOnly(2026, 3, 14)", "0001-01-01;9999-12-31;2026-03-14", "dateOnly", null)]
        [DataRow("TimeOnly", "TimeOnly.MinValue, TimeOnly.MaxValue, new TimeOnly(9, 30, 0, 500)", "00:00:00;23:59:59.9999999;09:30:00.5", "timeOnly", "00:00:00.0000000;23:59:59.9999999;09:30:00.5000000")]
        [DataRow("TimeSpan", "TimeSpan.MinValue, TimeSpan.MaxValue, TimeSpan.FromTicks(-1)", "-P10675199DT2H48M5.4775808S;P10675199DT2H48M5.4775807S;-PT0.0000001S", "TimeSpan", "-10675199.02:48:05.4775808;10675199.02:48:05.4775807;-00:00:00.0000001")]
        [DataRow("Guid", "Guid.Empty, new Guid(\"0f8fad5b-d9cb-469f-a165-70867728950e\"), new Guid(\"ffffffff-ffff-ffff-ffff-ffffffffffff\")",
            "00000000-0000-0000-0000-000000000000;0f8fad5b-d9cb-469f-a165-70867728950e;ffffffff-ffff-ffff-ffff-ffffffffffff", "guid", null)]
        public void Scalar_IsWrittenByTheFastPathAsTheReflectionResolverWritesIt_AndReadBack(string type, string values, string lexical, string itemName, string? shown)
        {
            Run(type, values).Should().Be(Expected(lexical.Split(';'), itemName, (shown ?? lexical).Split(';')));
        }

        [TestMethod]
        public void String_IsWrittenByTheFastPathAsTheReflectionResolverWritesIt_AndReadBack()
        {
            // An empty string is an element with no content; a string that is null is nil, as the nullable element shows.
            Run("string", "\"\", \"a b\", \"\\u00e9\\U0001F600\"").Should().Be(Expected(["", "a b", "é\U0001F600"], "string", ["''", "'a b'", "'é\U0001F600'"]));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns what the program gives for three values of a type.
        /// </summary>
        /// <param name="lexical">The lexical form of each value, as the writer writes it.</param>
        /// <param name="itemName">The name of an item of the wrapped collection: the schema name of the type.</param>
        /// <param name="shown">Each value as the program shows what it read back.</param>
        /// <returns>The three results of <c>Both.Write</c>, one line after another.</returns>
        private static string Expected(string[] lexical, string itemName, string[] shown)
        {
            string Element(string name, string value) => value.Length == 0 ? "<" + name + "></" + name + ">" : "<" + name + ">" + value + "</" + name + ">";
            var items = string.Concat(lexical.Select(value => Element("L", value)));
            var wrapped = string.Concat(lexical.Select(value => Element(itemName, value)));
            var all = string.Join(",", shown);
            var nil = "<N" + GeneratedProgram.Nil + "/>";
            return string.Join("\n",
                "<Holder A=\"" + lexical[0] + "\">" + Element("E", lexical[1]) + Element("N", lexical[2]) + items + "<W>" + wrapped + "</W></Holder>",
                "fast path: same", "reflection: same",
                shown[0] + "|" + shown[1] + "|" + shown[2] + "|" + all + "|" + all, shown[0] + "|" + shown[1] + "|" + shown[2] + "|" + all + "|" + all,
                "<Holder A=\"" + lexical[0] + "\">" + Element("E", lexical[1]) + nil + "<W" + GeneratedProgram.Nil + "/></Holder>",
                "fast path: same", "reflection: same",
                shown[0] + "|" + shown[1] + "|null|null|null", shown[0] + "|" + shown[1] + "|null|null|null",
                "<Texted A=\"" + lexical[0] + "\">" + lexical[1] + "</Texted>",
                "fast path: same", "reflection: same",
                shown[0] + "|" + shown[1], shown[0] + "|" + shown[1]);
        }

        /// <summary>
        /// Compiles and runs <see cref="Program"/> for a type.
        /// </summary>
        /// <param name="type">The C# name of the type.</param>
        /// <param name="values">The C# expressions of three values of the type, separated by commas.</param>
        /// <returns>What the program returned.</returns>
        private static string Run(string type, string values)
        {
            return XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Program.Replace("TYPE", type).Replace("VALUES", values) + GeneratedProgram.Harness);
        }

        #endregion

    }

}
