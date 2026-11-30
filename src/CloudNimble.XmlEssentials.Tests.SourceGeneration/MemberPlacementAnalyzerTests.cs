using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CloudNimble.XmlEssentials.SourceGeneration;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// <see cref="MemberPlacementAnalyzer"/> run through a real compilation: each pair of attributes that put a member in
    /// different places is reported with its id, severity, message and the member it is on, and attributes that go
    /// together are not.
    /// </summary>
    [TestClass]
    public class MemberPlacementAnalyzerTests
    {

        #region Fields

        private const string Head = "using System.Collections.Generic;\nusing CloudNimble.Text.Xml.Serialization;\npublic sealed class C\n{\n";

        private const string Refused = ", which cannot be used together, and the serializer refuses the type when it is first used; keep [{0}] or [{1}]";

        #endregion

        #region Public Methods

        [TestMethod]
        public async Task AnArrayWithAnElement_IsReported_AsRefused()
        {
            // The binder refuses the pair whether or not the member is mapped as a collection, as
            // System.Xml.Serialization does.
            (await Analyze("[XmlArray(\"w\"), XmlElement(\"e\")] public List<string> Tags { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Tags 'C.Tags' has both [XmlElement] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlElement", "XmlArray"));
            (await Analyze("[XmlElement<string>(\"e\"), XmlArray] public List<string> Tags;"))
                .Should().Equal("Error XMLESS023 4:Tags 'C.Tags' has both [XmlElement<string>] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlElement<string>", "XmlArray"));
            (await Analyze("[XmlArray, XmlElement(\"e\")] public string? Name { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Name 'C.Name' has both [XmlElement] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlElement", "XmlArray"));
            (await Analyze(
                "public sealed class Joined : XmlConverter<List<string>> { public override List<string> Read(ref CloudNimble.Text.Xml.Utf8XmlReader reader, System.Type typeToConvert, CloudNimble.Text.Xml.XmlSerializerOptions options) => new(); public override void Write(CloudNimble.Text.Xml.Utf8XmlWriter writer, List<string> value, CloudNimble.Text.Xml.XmlSerializerOptions options) { } }\n"
                + "[XmlArray, XmlElement, XmlConverter<Joined>] public List<string> Tags { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 5:Tags 'C.Tags' has both [XmlElement] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlElement", "XmlArray"));
        }

        [TestMethod]
        public async Task AttributesBesideExtensionData_AreReported_AsRefused()
        {
            // Extension data is a place in the document like any other, and the binder refuses it beside another,
            // [XmlArrayItem] among them.
            (await Analyze("[XmlExtensionData, XmlElement] public XmlExtensionData? Extra { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Extra 'C.Extra' has both [XmlExtensionData] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlExtensionData", "XmlElement"));
            (await Analyze("[XmlMixed, XmlExtensionData] public XmlExtensionData? Extra { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Extra 'C.Extra' has both [XmlExtensionData] and [XmlMixed]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlExtensionData", "XmlMixed"));
            (await Analyze("[XmlArrayItem(\"i\"), XmlExtensionData] public XmlExtensionData? Extra { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Extra 'C.Extra' has both [XmlExtensionData] and [XmlArrayItem]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlExtensionData", "XmlArrayItem"));
        }

        [TestMethod]
        public async Task AttributesThatGoTogether_AreNotReported()
        {
            // The items of a collection are named with or without a wrapper, a choice is several element attributes,
            // and text written as CDATA is text.
            (await Analyze(
                "[XmlAttribute] public string? A { get; set; }\n"
                + "[XmlElement] public string? B { get; set; }\n"
                + "[XmlText] public string? T { get; set; }\n"
                + "[XmlArray] public List<string> Plain { get; set; } = new();\n"
                + "[XmlArray(\"w\"), XmlArrayItem(\"i\")] public List<string> W { get; set; } = new();\n"
                + "[XmlElement(\"e\"), XmlArrayItem(\"i\")] public List<string> E { get; set; } = new();\n"
                + "[XmlArray, XmlArrayItem<int>(\"n\"), XmlArrayItem<string>(\"s\")] public List<object> Items { get; set; } = new();\n"
                + "[XmlElement<int>(\"n\"), XmlElement<string>(\"s\")] public object? Choice { get; set; }\n"
                + "[XmlText, XmlCData] public string? Body { get; set; }\n"
                + "[XmlExtensionData] public XmlExtensionData? Extra { get; set; }\n"
                + "[XmlMixed] public List<XmlMixedContentItem> Content { get; set; } = new();\n"
                + "[XmlAttribute, XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull), XmlPropertyName(\"p\")] public string? P { get; set; }\n"
                + "[XmlElement] public string? Field;")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task AttributesThatPutAMemberInTwoPlaces_AreReported_AsRefused()
        {
            (await Analyze("[XmlAttribute, XmlElement] public string? Code { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement"));
            (await Analyze("[XmlElement(\"n\"), XmlAttribute] public int Count;"))
                .Should().Equal("Error XMLESS023 4:Count 'C.Count' has both [XmlAttribute] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement"));
            (await Analyze("[XmlAttribute, XmlElement<string>] public string? Code { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlElement<string>]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement<string>"));
            (await Analyze("[XmlArray, XmlAttribute] public string? Code;"))
                .Should().Equal("Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlArray"));
            (await Analyze("[XmlAttribute, XmlArrayItem(\"i\")] public string? Code { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlArrayItem]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlArrayItem"));
            (await Analyze("[XmlText, XmlAttribute] public string? Body { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Body 'C.Body' has both [XmlText] and [XmlAttribute]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlText", "XmlAttribute"));
            (await Analyze("[XmlCData, XmlElement] public string? Body { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Body 'C.Body' has both [XmlCData] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlCData", "XmlElement"));
            (await Analyze("[XmlElement<string>, XmlText] public string? Body { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Body 'C.Body' has both [XmlText] and [XmlElement<string>]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlText", "XmlElement<string>"));
            (await Analyze("[XmlText, XmlArrayItem<string>(\"i\")] public string? Body { get; set; }"))
                .Should().Equal("Error XMLESS023 4:Body 'C.Body' has both [XmlText] and [XmlArrayItem<string>]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlText", "XmlArrayItem<string>"));
            (await Analyze("[XmlMixed, XmlText] public List<XmlMixedContentItem> Content { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Content 'C.Content' has both [XmlMixed] and [XmlText]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlMixed", "XmlText"));
            (await Analyze("[XmlMixed, XmlAttribute] public List<XmlMixedContentItem> Content { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Content 'C.Content' has both [XmlMixed] and [XmlAttribute]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlMixed", "XmlAttribute"));
            (await Analyze("[XmlMixed, XmlElement] public List<XmlMixedContentItem> Content { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Content 'C.Content' has both [XmlMixed] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlMixed", "XmlElement"));
            (await Analyze("[XmlMixed, XmlArrayItem(\"i\")] public List<XmlMixedContentItem> Content { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Content 'C.Content' has both [XmlMixed] and [XmlArrayItem]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlMixed", "XmlArrayItem"));
        }

        [TestMethod]
        public async Task GeneratedCode_IsNotAnalyzed()
        {
            (await Analyze("[XmlAttribute, XmlElement] public string? Code { get; set; }", "// <auto-generated/>\n")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("[XmlIgnore, XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "a bare XmlIgnore")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.Always), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "XmlIgnore with Always")]
        [DataRow("[XmlIgnore, XmlExtensionData, XmlAttribute] public XmlExtensionData? Code { get; set; }", DisplayName = "ignored extension data")]
        [DataRow("[XmlAttribute, XmlElement] private string? Code { get; set; }\npublic string? Use() => Code;", DisplayName = "a private property")]
        [DataRow("[XmlAttribute, XmlElement] public string? Code { private get; set; }\npublic string? Use() => Code;", DisplayName = "a property whose getter is not public")]
        [DataRow("[XmlAttribute, XmlElement] internal string? Code;", DisplayName = "an internal field")]
        [DataRow("[XmlAttribute, XmlElement] public static string? Code { get; set; }", DisplayName = "a static property")]
        [DataRow("[XmlAttribute, XmlElement] public static string? Code;", DisplayName = "a static field")]
        [DataRow("[XmlAttribute, XmlElement] public const string Code = \"c\";", DisplayName = "a constant")]
        [DataRow("[XmlAttribute, XmlElement] public string this[int index] { get => \"\"; set { } }", DisplayName = "an indexer")]
        [DataRow("[XmlAttribute, XmlElement] public string? Code { set { } }", DisplayName = "a property with no getter")]
        public async Task MembersTheBinderDoesNotMap_AreNotReported(string members)
        {
            // The binder turns these away before it looks at their placements, so it does not refuse the type.
            (await Analyze(members)).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.Never), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "Never")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNull), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "WhenWritingNull")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingNullReference), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "WhenWritingNullReference")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.WhenWritingDefault), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "WhenWritingDefault")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.WhenWriting), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "WhenWriting")]
        [DataRow("[XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute, XmlElement] public string? Code { get; set; }", DisplayName = "WhenReading")]
        [DataRow("[XmlInclude, XmlAttribute, XmlElement] private string? Code { get; set; }\npublic string? Use() => Code;", DisplayName = "an included private property")]
        [DataRow("[XmlInclude, XmlAttribute, XmlElement] internal string? Code;", DisplayName = "an included internal field")]
        [DataRow("[XmlAttribute, XmlElement] public string? Code { get; private set; }", DisplayName = "a property whose setter is not public")]
        public async Task MembersTheBinderMaps_AreReported_AsRefused(string members)
        {
            // Every other ignore condition still maps the member, and so does [XmlInclude] on one that is not public.
            (await Analyze(members))
                .Should().Equal("Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement"));
        }

        [TestMethod]
        public async Task MixedContentInAWrapper_IsReported_AsRefused()
        {
            (await Analyze("[XmlArray(\"w\"), XmlMixed] public List<XmlMixedContentItem> Content { get; set; } = new();"))
                .Should().Equal("Error XMLESS023 4:Content 'C.Content' has both [XmlMixed] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlMixed", "XmlArray"));
        }

        [TestMethod]
        public async Task PlacementsOfAnOverriddenMember_AreThoseOfTheMemberItself()
        {
            // The binder reads the attributes declared on the member it binds, which is the override: those of the
            // member it overrides are not inherited.
            (await Analyze("public class Base { [XmlElement] public virtual string? Name { get; set; } }\npublic sealed class Derived : Base { [XmlAttribute] public override string? Name { get; set; } }")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task SuppressedDiagnostic_IsNotReported()
        {
            (await Analyze("#pragma warning disable XMLESS023\n[XmlAttribute, XmlElement] public string? Code { get; set; }\n#pragma warning restore XMLESS023")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task ThreePlacements_AreReportedAsEachPair()
        {
            (await Analyze("[XmlElement, XmlAttribute, XmlExtensionData] public XmlExtensionData? Extra { get; set; }")).Should().Equal(
                "Error XMLESS023 4:Extra 'C.Extra' has both [XmlExtensionData] and [XmlAttribute]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlExtensionData", "XmlAttribute"),
                "Error XMLESS023 4:Extra 'C.Extra' has both [XmlExtensionData] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlExtensionData", "XmlElement"),
                "Error XMLESS023 4:Extra 'C.Extra' has both [XmlAttribute] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement"));

            // The first pair is the one the binder names when it refuses the member.
            (await Analyze("[XmlArray, XmlElement, XmlAttribute] public string? Code { get; set; }")).Should().Equal(
                "Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlElement]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlElement"),
                "Error XMLESS023 4:Code 'C.Code' has both [XmlAttribute] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlAttribute", "XmlArray"),
                "Error XMLESS023 4:Code 'C.Code' has both [XmlElement] and [XmlArray]" + string.Format(CultureInfo.InvariantCulture, Refused, "XmlElement", "XmlArray"));
        }

        [TestMethod]
        public async Task TheAttributesOfSystemXmlSerialization_AreNotLookedAt()
        {
            // The base class library has attributes of the same names, which the runtime library does not read.
            (await Analyze("[System.Xml.Serialization.XmlAttribute, System.Xml.Serialization.XmlElement, System.Xml.Serialization.XmlText] public string? Code { get; set; }")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task WithoutTheRuntimeLibrary_AttributesOfTheSameName_AreNotReported()
        {
            // A project may reference the analyzer without the library. Attributes of its own with the same names are
            // not the library's.
            var tree = CSharpSyntaxTree.ParseText(
                "public sealed class XmlAttributeAttribute : System.Attribute { }\n"
                + "public sealed class XmlElementAttribute : System.Attribute { }\n"
                + "public sealed class C { [XmlAttribute, XmlElement] public int Count { get; set; } }\n",
                new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("AnalyzerTests", [tree], GeneratorTestHost.PlatformOnlyReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            compilation.GetDiagnostics().Should().BeEmpty();
            (await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new MemberPlacementAnalyzer())).GetAnalyzerDiagnosticsAsync()).Should().BeEmpty();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Compiles a class that holds <paramref name="members"/> and runs the analyzer on it.
        /// </summary>
        /// <param name="members">The members of the class, one per line, starting on line 4.</param>
        /// <param name="header">Text before the class, such as a generated-code comment.</param>
        /// <returns>Each diagnostic as its severity, id, zero-based line, the source it points at, and its message.</returns>
        private static async Task<List<string>> Analyze(string members, string header = "")
        {
            var source = header + Head + members + "\n}\n";
            var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create(
                "AnalyzerTests",
                [tree],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
            compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new MemberPlacementAnalyzer())).GetAnalyzerDiagnosticsAsync();
            var offset = header.Count(character => character == '\n');
            return [.. diagnostics.Select(diagnostic => diagnostic.Severity + " " + diagnostic.Id + " "
                + (diagnostic.Location.GetLineSpan().StartLinePosition.Line - offset) + ":" + source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
                + " " + diagnostic.GetMessage(CultureInfo.InvariantCulture))];
        }

        #endregion

    }

}
