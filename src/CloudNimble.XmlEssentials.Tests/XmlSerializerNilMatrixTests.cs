using System;
using System.Collections.Generic;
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
    /// The four ways an element or a wrapper can be declared, through the reflection resolver: required says the element
    /// must be present, and <c>IsNullable = false</c> says it is never nil. Each row reads a document where the member
    /// is absent, empty, nil and holds a value, then writes the member holding null and holding a value.
    /// </summary>
    [TestClass]
    public class XmlSerializerNilMatrixTests
    {

        #region Fields

        private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";

        private static readonly XmlSerializerOptions Bare = new() { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void Element_Optional_MayBeAbsent_AndMayBeNil()
        {
            ElementRow<NilCaseOptional>(static v => v.Value, static () => new NilCaseOptional { Value = null }, static () => new NilCaseOptional { Value = "a" }).Should().Be(
                "null\n" +
                "''\n" +
                "null\n" +
                "'a'\n" +
                "<NilCaseOptional><Value xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></NilCaseOptional>\n" +
                "<NilCaseOptional><Value>a</Value></NilCaseOptional>");
        }

        [TestMethod]
        public void Element_Required_MustBePresent_AndMayBeNil()
        {
            ElementRow<NilCaseRequired>(static v => v.Value, static () => new NilCaseRequired { Value = null }, static () => new NilCaseRequired { Value = "a" }).Should().Be(
                "XmlException: The required member 'Value' is missing. Path: /NilCaseRequired | LineNumber: 1 | BytePositionInLine: 19.\n" +
                "''\n" +
                "null\n" +
                "'a'\n" +
                "<NilCaseRequired><Value xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></NilCaseRequired>\n" +
                "<NilCaseRequired><Value>a</Value></NilCaseRequired>");
        }

        [TestMethod]
        public async Task Element_Required_Nil_IsReadAsNull_FromAStream()
        {
            var bytes = Encoding.UTF8.GetBytes("<NilCaseRequired><Value" + Nil + "/></NilCaseRequired>");
            var read = (await XmlSerializer.DeserializeAsync<NilCaseRequired>(new TrickleStream(bytes, 7), Bare))!;
            (read.Value ?? "null").Should().Be("null");
        }

        [TestMethod]
        public void Element_OptionalNeverNil_MayBeAbsent_AndIsNeverNil()
        {
            ElementRow<NilCaseOptionalNeverNil>(static v => v.Value, static () => new NilCaseOptionalNeverNil { Value = null }, static () => new NilCaseOptionalNeverNil { Value = "a" }).Should().Be(
                "null\n" +
                "''\n" +
                "XmlException: The member 'Value' cannot be nil. Path: /NilCaseOptionalNeverNil/Value | LineNumber: 1 | BytePositionInLine: 103.\n" +
                "'a'\n" +
                "<NilCaseOptionalNeverNil/>\n" +
                "<NilCaseOptionalNeverNil><Value>a</Value></NilCaseOptionalNeverNil>");
        }

        [TestMethod]
        public void Element_RequiredNeverNil_MustBePresent_AndIsNeverNil_SoANullIsRefusedOnWrite()
        {
            ElementRow<NilCaseRequiredNeverNil>(static v => v.Value, static () => new NilCaseRequiredNeverNil { Value = null! }, static () => new NilCaseRequiredNeverNil { Value = "a" }).Should().Be(
                "XmlException: The required member 'Value' is missing. Path: /NilCaseRequiredNeverNil | LineNumber: 1 | BytePositionInLine: 27.\n" +
                "''\n" +
                "XmlException: The member 'Value' cannot be nil. Path: /NilCaseRequiredNeverNil/Value | LineNumber: 1 | BytePositionInLine: 103.\n" +
                "'a'\n" +
                "XmlException: The required property or field 'Value' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NilCaseRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /NilCaseRequiredNeverNil.\n" +
                "<NilCaseRequiredNeverNil><Value>a</Value></NilCaseRequiredNeverNil>");
        }

        [TestMethod]
        public void RequiredNeverNil_NullIsRefused_UnderEveryIgnoreConditionThatWritesTheMember()
        {
            // Leaving the element out is the other document the reader refuses, so a condition that leaves a null out
            // does not make the null writable. Only a member that is never written writes nothing for it.
            const string Refused = "XmlException: The required property or field 'Value' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NilCaseRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /NilCaseRequiredNeverNil.";
            var rows = new List<string>();
            foreach (var condition in new[] { XmlIgnoreCondition.Never, XmlIgnoreCondition.WhenWritingNull, XmlIgnoreCondition.WhenWritingDefault, XmlIgnoreCondition.WhenWritingNullReference })
            {
                rows.Add(condition + ": " + Write(new NilCaseRequiredNeverNil { Value = null! }, new XmlSerializerOptions(Bare) { DefaultIgnoreCondition = condition }));
            }

            rows.Add("member WhenWritingNull: " + Write(new SkippedRequiredNeverNil { Value = null! }, Bare));
            rows.Add("member WhenWriting: " + Write(new UnwrittenRequiredNeverNil { Value = null! }, Bare));

            string.Join("\n", rows).Should().Be(
                "Never: " + Refused + "\n" +
                "WhenWritingNull: " + Refused + "\n" +
                "WhenWritingDefault: " + Refused + "\n" +
                "WhenWritingNullReference: " + Refused + "\n" +
                "member WhenWritingNull: XmlException: The required property or field 'Value' on type 'CloudNimble.XmlEssentials.Tests.POCOs.SkippedRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /SkippedRequiredNeverNil.\n" +
                "member WhenWriting: <UnwrittenRequiredNeverNil/>");
        }

        [TestMethod]
        public void RequiredMembers_OfEveryKind_FollowTheSameRule()
        {
            // A constructor parameter, a field made required by [XmlRequired], and a member that may hold a derived type:
            // each may be nil unless it says it is never nil, and one that must be present and is never nil refuses a
            // null on write. A constructor parameter with no default is required while the options say so, and one with
            // a default is not. A collection with no wrapper has no element of its own: its items are its elements, so
            // a nil one is a null item, and a null collection writes nothing, whatever IsNullable says.
            var fields = new XmlSerializerOptions(Bare) { IncludeFields = true };
            var lenient = new XmlSerializerOptions(Bare) { RespectRequiredConstructorParameters = false };
            var rows = new List<string>
            {
                Read<NilCaseRecord>("<NilCaseRecord><Name" + Nil + "/><Code>c</Code></NilCaseRecord>", static r => (r.Name ?? "null") + "," + r.Code),
                Read<NilCaseRecord>("<NilCaseRecord><Name>n</Name><Code" + Nil + "/></NilCaseRecord>", static r => r.Name + "," + r.Code),
                Read<NilCaseRecord>("<NilCaseRecord><Name>n</Name></NilCaseRecord>", static r => r.Name + "," + r.Code),
                Write(new NilCaseRecord(null, null!), Bare),
                Write(new NilCaseRecord(null, null!), lenient),
                Write(new NilCaseRecord("n", "c", null), Bare),
                Read<NilCaseField>("<NilCaseField><Code>c</Code><Note" + Nil + "/></NilCaseField>", static f => f.Code + "," + (f.Note ?? "null"), fields),
                Read<NilCaseField>("<NilCaseField><Code" + Nil + "/><Note>n</Note></NilCaseField>", static f => f.Code + "," + f.Note, fields),
                Write(new NilCaseField { Code = null!, Note = null }, fields),
                Read<RequiredNeverNilShelf>("<RequiredNeverNilShelf><Featured" + Nil + "/><Tag>a</Tag></RequiredNeverNilShelf>", static s => s.Featured.Title + "," + s.Tag.Count),
                Write(new RequiredNeverNilShelf { Featured = null!, Tag = ["a"] }, Bare),
                Write(new RequiredNeverNilShelf { Featured = new Book { Title = "t" }, Tag = null! }, Bare),
                Read<RequiredNeverNilShelf>("<RequiredNeverNilShelf><Book><Title>t</Title></Book></RequiredNeverNilShelf>", static s => s.Featured.Title + "," + s.Tag.Count),
                Read<RequiredNeverNilShelf>("<RequiredNeverNilShelf><Book><Title>t</Title></Book><Tag" + Nil + "/></RequiredNeverNilShelf>", static s => s.Featured.Title + "," + s.Tag.Count + "," + (s.Tag[0] ?? "null")),
            };

            string.Join("\n", rows).Should().Be(
                "null,c\n" +
                "XmlException: The member 'Code' cannot be nil. Path: /NilCaseRecord/Code | LineNumber: 1 | BytePositionInLine: 106.\n" +
                "XmlException: The required constructor parameter 'Code' is missing. Path: /NilCaseRecord | LineNumber: 1 | BytePositionInLine: 46.\n" +
                "XmlException: The required property or field 'Code' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NilCaseRecord' doesn't allow getting null values, because its element cannot be nil. Path: /NilCaseRecord.\n" +
                "<NilCaseRecord><Name xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></NilCaseRecord>\n" +
                "<NilCaseRecord><Name>n</Name><Code>c</Code></NilCaseRecord>\n" +
                "c,null\n" +
                "XmlException: The member 'Code' cannot be nil. Path: /NilCaseField/Code | LineNumber: 1 | BytePositionInLine: 91.\n" +
                "XmlException: The required property or field 'Code' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NilCaseField' doesn't allow getting null values, because its element cannot be nil. Path: /NilCaseField.\n" +
                "XmlException: The member 'Featured' cannot be nil. Path: /RequiredNeverNilShelf/Featured | LineNumber: 1 | BytePositionInLine: 104.\n" +
                "XmlException: The required property or field 'Featured' on type 'CloudNimble.XmlEssentials.Tests.POCOs.RequiredNeverNilShelf' doesn't allow getting null values, because its element cannot be nil. Path: /RequiredNeverNilShelf.\n" +
                "<RequiredNeverNilShelf><Book><Title>t</Title><Author xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Book></RequiredNeverNilShelf>\n" +
                "XmlException: The required member 'Tag' is missing. Path: /RequiredNeverNilShelf | LineNumber: 1 | BytePositionInLine: 77.\n" +
                "t,1,null");
        }

        [TestMethod]
        public void RequiredMember_UnderAnIgnoreConditionThatLeavesANullOut_IsLeftOut_WhetherOrNotIsNullableIsWritten()
        {
            // IsNullable = true states the default, so it changes nothing here: the ignore condition leaves the null out,
            // and the document then misses the required member, with the attribute and without it.
            var whenNull = new XmlSerializerOptions(Bare) { DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull };
            (Write(new NilCaseRequired { Value = null }, whenNull) + "\n" + Write(new NillableRequiredShipment { Count = null, Shipped = null }, whenNull))
                .Should().Be("<NilCaseRequired/>\n<NillableRequiredShipment/>");
        }

        [TestMethod]
        public void RequiredNeverNil_ThatClosesACycle_IsRefused_AsANullIs()
        {
            var node = new RequiredNeverNilNode { Child = null!, Name = "a" };
            node.Child = node;
            Write(node, new XmlSerializerOptions(Bare) { ReferenceHandler = XmlReferenceHandler.IgnoreCycles }).Should().Be(
                "XmlException: The required property or field 'Child' on type 'CloudNimble.XmlEssentials.Tests.POCOs.RequiredNeverNilNode' doesn't allow getting null values, because its element cannot be nil. Path: /RequiredNeverNilNode.");
        }

        [TestMethod]
        public void RespectNullableAnnotations_IsIndependentOfRequiredAndNil()
        {
            // A required member that may be nil is still refused a null its annotation does not allow, and a required
            // member that is never nil refuses a null for that reason first.
            var strict = new XmlSerializerOptions(Bare) { RespectNullableAnnotations = true };
            (Read<RequiredCatalog>("<RequiredCatalog><Title" + Nil + "/></RequiredCatalog>", static c => c.Title ?? "null", strict) + "\n"
                + Read<RequiredCatalog>("<RequiredCatalog><Title" + Nil + "/></RequiredCatalog>", static c => c.Title ?? "null") + "\n"
                + Read<NilCaseRequired>("<NilCaseRequired><Value" + Nil + "/></NilCaseRequired>", static c => c.Value ?? "null", strict) + "\n"
                + Write(new NilCaseRequiredNeverNil { Value = null! }, strict)).Should().Be(
                    "XmlException: The property or field 'Title' on type 'CloudNimble.XmlEssentials.Tests.POCOs.RequiredCatalog' doesn't allow setting null values. Consider updating its nullability annotation. Path: /RequiredCatalog/Title | LineNumber: 1 | BytePositionInLine: 95.\n" +
                    "null\n" +
                    "null\n" +
                    "XmlException: The required property or field 'Value' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NilCaseRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /NilCaseRequiredNeverNil.");
        }

        [TestMethod]
        public void Wrapper_Optional_MayBeAbsent_AndMayBeNil()
        {
            WrapperRow<WrappedNilCaseOptional>(static v => v.Items, static () => new WrappedNilCaseOptional { Items = null }, static () => new WrappedNilCaseOptional { Items = ["a"] }).Should().Be(
                "null\n" +
                "[]\n" +
                "null\n" +
                "[a]\n" +
                "<WrappedNilCaseOptional><Items xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></WrappedNilCaseOptional>\n" +
                "<WrappedNilCaseOptional><Items><string>a</string></Items></WrappedNilCaseOptional>");
        }

        [TestMethod]
        public void Wrapper_Required_MustBePresent_AndMayBeNil()
        {
            WrapperRow<WrappedNilCaseRequired>(static v => v.Items, static () => new WrappedNilCaseRequired { Items = null }, static () => new WrappedNilCaseRequired { Items = ["a"] }).Should().Be(
                "XmlException: The required member 'Items' is missing. Path: /WrappedNilCaseRequired | LineNumber: 1 | BytePositionInLine: 26.\n" +
                "[]\n" +
                "null\n" +
                "[a]\n" +
                "<WrappedNilCaseRequired><Items xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></WrappedNilCaseRequired>\n" +
                "<WrappedNilCaseRequired><Items><string>a</string></Items></WrappedNilCaseRequired>");
        }

        [TestMethod]
        public void Wrapper_OptionalNeverNil_MayBeAbsent_AndIsNeverNil()
        {
            WrapperRow<WrappedNilCaseOptionalNeverNil>(static v => v.Items, static () => new WrappedNilCaseOptionalNeverNil { Items = null }, static () => new WrappedNilCaseOptionalNeverNil { Items = ["a"] }).Should().Be(
                "null\n" +
                "[]\n" +
                "XmlException: The member 'Items' cannot be nil. Path: /WrappedNilCaseOptionalNeverNil/Items | LineNumber: 1 | BytePositionInLine: 110.\n" +
                "[a]\n" +
                "<WrappedNilCaseOptionalNeverNil/>\n" +
                "<WrappedNilCaseOptionalNeverNil><Items><string>a</string></Items></WrappedNilCaseOptionalNeverNil>");
        }

        [TestMethod]
        public void Wrapper_RequiredNeverNil_MustBePresent_AndIsNeverNil_SoANullIsRefusedOnWrite()
        {
            WrapperRow<WrappedNilCaseRequiredNeverNil>(static v => v.Items, static () => new WrappedNilCaseRequiredNeverNil { Items = null! }, static () => new WrappedNilCaseRequiredNeverNil { Items = ["a"] }).Should().Be(
                "XmlException: The required member 'Items' is missing. Path: /WrappedNilCaseRequiredNeverNil | LineNumber: 1 | BytePositionInLine: 34.\n" +
                "[]\n" +
                "XmlException: The member 'Items' cannot be nil. Path: /WrappedNilCaseRequiredNeverNil/Items | LineNumber: 1 | BytePositionInLine: 110.\n" +
                "[a]\n" +
                "XmlException: The required property or field 'Items' on type 'CloudNimble.XmlEssentials.Tests.POCOs.WrappedNilCaseRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /WrappedNilCaseRequiredNeverNil.\n" +
                "<WrappedNilCaseRequiredNeverNil><Items><string>a</string></Items></WrappedNilCaseRequiredNeverNil>");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reads the four documents of an element member <c>Value</c> and writes the two values.
        /// </summary>
        private static string ElementRow<T>(Func<T, string?> value, Func<T> holdingNull, Func<T> holdingValue)
        {
            var root = typeof(T).Name;
            string Show(T read) => value(read) is { } text ? "'" + text + "'" : "null";
            return string.Join("\n",
                Read<T>("<" + root + "/>", Show),
                Read<T>("<" + root + "><Value/></" + root + ">", Show),
                Read<T>("<" + root + "><Value" + Nil + "/></" + root + ">", Show),
                Read<T>("<" + root + "><Value>a</Value></" + root + ">", Show),
                Write(holdingNull(), Bare),
                Write(holdingValue(), Bare));
        }

        /// <summary>
        /// Reads a document, and shows what was read or the exception that refused it.
        /// </summary>
        private static string Read<T>(string xml, Func<T, string> show, XmlSerializerOptions? options = null)
        {
            try
            {
                return show(XmlSerializer.Deserialize<T>(xml, options ?? Bare)!);
            }
            catch (XmlException ex)
            {
                return ex.GetType().Name + ": " + ex.Message;
            }
        }

        /// <summary>
        /// Writes a value, and shows the document or the exception that refused it.
        /// </summary>
        private static string Write<T>(T value, XmlSerializerOptions options)
        {
            try
            {
                return XmlSerializer.Serialize(value, options);
            }
            catch (XmlException ex)
            {
                return ex.GetType().Name + ": " + ex.Message;
            }
        }

        /// <summary>
        /// Reads the four documents of a wrapped collection member <c>Items</c> and writes the two values.
        /// </summary>
        private static string WrapperRow<T>(Func<T, List<string>?> items, Func<T> holdingNull, Func<T> holdingValue)
        {
            var root = typeof(T).Name;
            string Show(T read) => items(read) is { } list ? "[" + string.Join(",", list) + "]" : "null";
            return string.Join("\n",
                Read<T>("<" + root + "/>", Show),
                Read<T>("<" + root + "><Items/></" + root + ">", Show),
                Read<T>("<" + root + "><Items" + Nil + "/></" + root + ">", Show),
                Read<T>("<" + root + "><Items><string>a</string></Items></" + root + ">", Show),
                Write(holdingNull(), Bare),
                Write(holdingValue(), Bare));
        }

        #endregion

    }

}
