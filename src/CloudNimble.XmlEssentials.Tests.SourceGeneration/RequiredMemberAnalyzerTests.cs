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
    /// <see cref="RequiredMemberAnalyzer"/> run through a real compilation that no generated context is in: each required
    /// member the runtime library refuses because it is never read is reported with its id, severity, message and the
    /// type it is bound through, and a member the document is still read into, or that the binder never reaches, is not.
    /// </summary>
    /// <remarks>
    /// <see cref="XmlSerializerGeneratedOptionsTests.RequiredMembersNeverRead_AreRefusedByTheBinder_AsTheAnalyzerReportsThem"/>
    /// runs the serializer on the shapes these tests are about.
    /// </remarks>
    [TestClass]
    public class RequiredMemberAnalyzerTests
    {

        #region Fields

        private const string Always = "' is required, and its ignore condition is XmlIgnoreCondition.Always, so it would never be read";

        private const string Head = "using System.Collections.Generic;\nusing CloudNimble.Text.Xml.Serialization;\n";

        private const string WhenReading = "' is required, and its ignore condition is XmlIgnoreCondition.WhenReading, so it would never be read";

        #endregion

        #region Public Methods

        [TestMethod]
        [DataRow("public Bad(string name) { Name = name; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }", DisplayName = "by its name")]
        [DataRow("public Bad(string NAME) { Name = NAME; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }", DisplayName = "by its name in another case")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlPropertyName(\"n\")] public string Name { get; }", DisplayName = "by the name of XmlPropertyName")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute(\"n\")] public string Name { get; }", DisplayName = "by the name of XmlAttribute")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute(AttributeName = \"n\")] public string Name { get; }", DisplayName = "by the AttributeName of XmlAttribute")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(\"n\")] public string Name { get; }", DisplayName = "by the name of XmlElement")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(ElementName = \"n\")] public string Name { get; }", DisplayName = "by the ElementName of XmlElement")]
        [DataRow("public Bad(object n) { Value = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement<int>(\"n\")] public object Value { get; }", DisplayName = "by the name of one XmlElement<T>")]
        [DataRow("public Bad(List<string> n) { Tags = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(\"n\")] public List<string> Tags { get; }", DisplayName = "by the name of XmlArray")]
        [DataRow("public Bad(List<string> n) { Tags = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(ElementName = \"n\")] public List<string> Tags { get; }", DisplayName = "by the ElementName of XmlArray")]
        public async Task AConstructorParameter_ThatFillsAMemberIgnoredWhenReading_IsNotReported(string members)
        {
            // A constructor parameter of the same name is still filled from the document, as System.Text.Json fills it.
            (await Analyze("public sealed class Bad\n{\n" + members + "\n}")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("public Bad() { Name = \"\"; }\npublic Bad(string name) { Name = name; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }", DisplayName = "a constructor the binder does not choose")]
        [DataRow("[System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public Bad() { Name = \"\"; }\n[XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name { get; set; }", DisplayName = "a constructor that sets the required members")]
        [DataRow("public Bad(string other = \"\") { Name = other; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(\"n\")] public string Name { get; }", DisplayName = "a parameter that matches nothing, and a member a naming policy does not name")]
        public async Task AConstructorParameter_ThatFillsNothing_LeavesTheMemberReported(string members)
        {
            (await Analyze("public sealed class Bad\n{\n" + members + "\n}")).Should().Equal("Error XMLESS017 2:Bad 'Bad.Name" + WhenReading);
        }

        [TestMethod]
        [DataRow("public Bad(string other) { Name = other; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }", DisplayName = "a parameter of another name")]
        [DataRow("public Bad(string x) { Name = x; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(\"\")] public string Name { get; }", DisplayName = "an empty element name, which is the member's own")]
        [DataRow("public Bad(string n) { Name = n; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(\"n\")] public string Name { get; }", DisplayName = "XmlArray on a member that is not a collection")]
        [DataRow("public Bad(object n) { Value = n; }\n[XmlElement<int>(\"n\"), XmlElement<string>(\"s\")] public object Value { get; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(\"w\")] public string Name { get; } = \"\";", DisplayName = "the name of one of a choice of elements")]
        [DataRow("public Bad(string name) { Name = name; }\npublic Bad(string name, int count) { Name = name; }\n[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }", DisplayName = "constructors the binder cannot choose between")]
        public async Task AConstructorTheBinderRefuses_IsReportedForThat_AndNotForTheMember(string members)
        {
            // The binder refuses the constructor before it reads a member: a parameter with no default that matches no
            // member, or more than one constructor to choose from. A choice of elements is written under the member's
            // own name, so its element names match no parameter.
            (await Analyze("public sealed class Bad\n{\n" + members + "\n}")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("XmlText", DisplayName = "text")]
        [DataRow("XmlCData", DisplayName = "CDATA")]
        public async Task AParameterThatMatchesNoMember_MayFillAMemberThroughANamingPolicy(string text)
        {
            // full_name matches FullName only through the snake_case naming policy, which the analyzer cannot see, so a
            // member whose XML name a policy makes is not reported. The serializer reads it under that policy. The text
            // of an element is named by its C# name whatever the policy is.
            (await Analyze("public sealed class Fine\n{\n"
                + "    public Fine(string full_name = \"\") { FullName = full_name; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute] public string FullName { get; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), " + text + "] public string Body { get; } = \"\";\n"
                + "}")).Should().Equal("Error XMLESS017 2:Fine 'Fine.Body" + WhenReading);
        }

        [TestMethod]
        [DataRow("public abstract class Shape { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"\"; }", DisplayName = "an abstract class with no derived types")]
        [DataRow("public interface IShape { [XmlRequired, XmlIgnore] string Name { get; set; } }", DisplayName = "an interface with no derived types")]
        [DataRow("[XmlPolymorphic(InferClosedTypePolymorphism = false)] public abstract class Shape { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"\"; }", DisplayName = "an abstract class whose derived types are not inferred")]
        public async Task AbstractTypesTheBinderDoesNotBind_AreNotReported(string types)
        {
            // An abstract class or an interface that declares no derived types is not a type the serializer supports, so
            // it is never bound. A class derived from one is bound with its members.
            (await Analyze(types)).Should().BeEmpty();
        }

        [TestMethod]
        public async Task AbstractTypesWithDerivedTypes_AreReported()
        {
            // An abstract type that declares derived types is bound for its members when a value is written as it, and
            // nothing creates it, so no constructor fills a member ignored when reading. A base class that declares the
            // derived types counts, and so does [XmlPolymorphic] asking for them to be inferred.
            (await Analyze("[XmlDerivedType<Circle>] public abstract class Shape { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"\"; }\n"
                + "public abstract class Round : Shape { }\n"
                + "public sealed class Circle : Round { public Circle(string name) { Name = name; } }\n"
                + "[XmlPolymorphic(InferClosedTypePolymorphism = true)] public abstract class Inferred { [XmlRequired, XmlIgnore] public string Code { get; set; } = \"\"; }"))
                .Should().Equal("Error XMLESS017 2:Shape 'Shape.Name" + WhenReading, "Error XMLESS017 3:Round 'Round.Name" + WhenReading, "Error XMLESS017 5:Inferred 'Inferred.Code" + Always);
        }

        [TestMethod]
        [DataRow("public sealed class Bad { [XmlIgnore] public required string Name { get; set; } }", DisplayName = "the required modifier")]
        [DataRow("public sealed class Bad { [XmlRequired] [XmlIgnore(Condition = XmlIgnoreCondition.Always)] public string Name { get; set; } = \"n\"; }", DisplayName = "the attribute")]
        [DataRow("public struct Bad { [XmlIgnore] public required string Name { get; set; } }", DisplayName = "a struct")]
        [DataRow("public sealed class Bad { [XmlRequired, XmlIgnore] public nint Name { get; set; } }", DisplayName = "a type that cannot be serialized")]
        [DataRow("public sealed class Bad { [XmlRequired, XmlIgnore, XmlAttribute] public List<string> Name { get; set; } = new(); }", DisplayName = "a complex type as an attribute")]
        [DataRow("public sealed class Bad { [XmlRequired, XmlIgnore, XmlExtensionData] public XmlExtensionData? Name { get; set; } }", DisplayName = "extension data")]
        [DataRow("public sealed class Bad { [XmlIgnore] public required string Name { get; set; }\n[XmlAttribute] public List<string> Other { get; set; } = new(); }", DisplayName = "beside a member the binder refuses")]
        [DataRow("[XmlDerivedType<Impl>] public interface Bad { [XmlRequired, XmlIgnore] string Name { get; set; } }\npublic sealed class Impl : Bad { public string Name { get; set; } = \"\"; }", DisplayName = "an interface with derived types")]
        public async Task Always_OnARequiredMember_IsReported(string types)
        {
            // A member that is always ignored is never read, and a constructor parameter of its name is given the
            // default of its type, so a requirement can never be met. The binder refuses it before it looks at anything
            // else about the type. No context lists the type.
            (await Analyze(types)).Should().Equal("Error XMLESS017 2:Bad 'Bad.Name" + Always);
        }

        [TestMethod]
        public async Task Always_WithAConstructorParameterOfItsName_IsReported()
        {
            // The parameter of a member that is always ignored is given the default of its type, not a value from the
            // document.
            (await Analyze("public sealed class Bad\n{\n    public Bad(string name) { Name = name; }\n    [XmlRequired, XmlIgnore] public string Name { get; }\n}"))
                .Should().Equal("Error XMLESS017 2:Bad 'Bad.Name" + Always);
        }

        [TestMethod]
        public async Task EachMemberIgnoredWhenReading_IsMatchedWithTheConstructor()
        {
            (await Analyze("public sealed class Bad\n{\n"
                + "    public Bad(string name, string other) { Name = name; Other = other; Third = \"\"; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Other { get; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Third { get; }\n"
                + "}")).Should().Equal("Error XMLESS017 2:Bad 'Bad.Third" + WhenReading);
        }

        [TestMethod]
        public async Task EachParameter_FillsOneMember_InTheOrderMembersAreWritten()
        {
            // A parameter fills the first member whose name it is, exactly or else without regard to case, in the order
            // members are written: attributes, then text, then elements, each by its order and then as declared.
            (await Analyze("public sealed class ByCase\n{\n"
                + "    public ByCase(string name) { Name = name; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string NAME { get; } = \"\";\n"
                + "}\n"
                + "public sealed class ByRank\n{\n"
                + "    public ByRank(string name) { Name = name; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; } = \"\";\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute] public string NAME { get; } = \"\";\n"
                + "}\n"
                + "public sealed class ByOrder\n{\n"
                + "    public ByOrder(string name) { Name = name; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlPropertyOrder(2)] public string Name { get; } = \"\";\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(Order = 1)] public string NAME { get; } = \"\";\n"
                + "}\n"
                + "public sealed class ByArrayOrder\n{\n"
                + "    public ByArrayOrder(List<string> tags) { Tags = tags; }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public List<string> Tags { get; } = new();\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(Order = -1)] public List<string> TAGS { get; } = new();\n"
                + "}")).Should().Equal(
                    "Error XMLESS017 2:ByCase 'ByCase.NAME" + WhenReading,
                    "Error XMLESS017 8:ByRank 'ByRank.Name" + WhenReading,
                    "Error XMLESS017 14:ByOrder 'ByOrder.Name" + WhenReading,
                    "Error XMLESS017 20:ByArrayOrder 'ByArrayOrder.Tags" + WhenReading);
        }

        [TestMethod]
        public async Task ExtensionData_IgnoredWhenReading_IsNotReported()
        {
            // Extension data takes what no other member maps whatever its ignore condition.
            (await Analyze("public sealed class C { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlExtensionData] public XmlExtensionData? Extra { get; set; } }")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("public sealed class C { [XmlIgnore] public required string Name; }", DisplayName = "the required modifier, always")]
        [DataRow("public sealed class C { [XmlRequired, XmlIgnore] public string Name = \"n\"; }", DisplayName = "the attribute, always")]
        [DataRow("public sealed class C { [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name; }", DisplayName = "the required modifier, when reading")]
        [DataRow("public sealed class C { [XmlRequired, XmlInclude, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] internal string Name = \"n\"; }", DisplayName = "an included field, when reading")]
        public async Task Fields_AreNotReported(string types)
        {
            // A field is bound only when the options include fields, which they do not by default, and [XmlInclude] does
            // not change that. The generator reports a field of a type a context binds with fields included.
            (await Analyze(types)).Should().BeEmpty();
        }

        [TestMethod]
        public async Task GeneratedCode_IsNotAnalyzed()
        {
            (await Analyze("public sealed class Bad { [XmlIgnore] public required string Name { get; set; } }", "// <auto-generated/>\n")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow(nameof(CloudNimble.Text.Xml.Serialization.XmlIgnoreCondition.Never), DisplayName = "never")]
        [DataRow(nameof(CloudNimble.Text.Xml.Serialization.XmlIgnoreCondition.WhenWriting), DisplayName = "when writing")]
        [DataRow(nameof(CloudNimble.Text.Xml.Serialization.XmlIgnoreCondition.WhenWritingDefault), DisplayName = "when writing the default")]
        [DataRow(nameof(CloudNimble.Text.Xml.Serialization.XmlIgnoreCondition.WhenWritingNull), DisplayName = "when writing null")]
        [DataRow(nameof(CloudNimble.Text.Xml.Serialization.XmlIgnoreCondition.WhenWritingNullReference), DisplayName = "when writing a null reference")]
        public async Task IgnoreConditions_ThatStillReadARequiredMember_AreNotReported(string condition)
        {
            // Each of these leaves the member out of what is written at most, so the document is still read into it.
            (await Analyze("public sealed class Fine { [XmlIgnore(Condition = XmlIgnoreCondition." + condition + ")] public required string Name { get; set; } }")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task InheritedMembers_AreMatchedWithTheConstructorOfTheTypeThatBindsThem()
        {
            // The base type is bound with no constructor that fills the member, and the derived type with one.
            (await Analyze("public class Base { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"n\"; }\n"
                + "public sealed class Derived : Base { public Derived(string name) { Name = name; } }"))
                .Should().Equal("Error XMLESS017 2:Base 'Base.Name" + WhenReading);
        }

        [TestMethod]
        public async Task InheritedMembers_AreReported_OnEachTypeThatBindsThem()
        {
            // Each type is bound with the members of its base types.
            (await Analyze("public class Base { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"n\"; }\npublic sealed class Derived : Base { }"))
                .Should().Equal("Error XMLESS017 2:Base 'Base.Name" + Always, "Error XMLESS017 3:Derived 'Derived.Name" + Always);
        }

        [TestMethod]
        public async Task MembersAlwaysIgnored_AreEachReported()
        {
            // The binder names the first in declaration order, base types first; each is reported.
            (await Analyze("public sealed class Two { [XmlRequired, XmlIgnore] public string First { get; set; } = \"\"; [XmlRequired, XmlIgnore] public string Second { get; set; } = \"\"; }\n"
                + "public sealed class Mixed { [XmlMixed, XmlIgnore] public required List<XmlMixedContentItem> Content { get; set; } }"))
                .Should().Equal("Error XMLESS017 2:Two 'Two.First" + Always, "Error XMLESS017 2:Two 'Two.Second" + Always, "Error XMLESS017 3:Mixed 'Mixed.Content" + Always);
        }

        [TestMethod]
        public async Task MembersOfADerivedTypeWithTheSameName_TakeThePlaceOfThoseOfTheBase()
        {
            // A member of a derived type with the same C# name and XML name replaces one of its base type, and an
            // ignored override stands for the property it overrides. An ignored member declared with new leaves the one
            // it hides, and so does a member of another type or one that overrides nothing.
            (await Analyze(
                "public class VirtualBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public virtual string Name { get; set; } = \"n\"; }\n"
                + "public sealed class PlainOverride : VirtualBase { public override string Name { get; set; } = \"d\"; }\n"
                + "public sealed class RenamedOverride : VirtualBase { [XmlElement(\"x\")] public override string Name { get; set; } = \"d\"; }\n"
                + "public sealed class IgnoredOverride : VirtualBase { [XmlIgnore] public override string Name { get; set; } = \"d\"; }\n"
                + "public class NewTypeOfVirtual : VirtualBase { [XmlIgnore] public new virtual int Name { get; set; } }\n"
                + "public class PlainBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"n\"; }\n"
                + "public sealed class NewMember : PlainBase { public new string Name { get; set; } = \"d\"; }\n"
                + "public sealed class IgnoredNewMember : PlainBase { [XmlIgnore] public new string Name { get; set; } = \"d\"; }\n"
                + "public class NewVirtualOverPlain : PlainBase { [XmlIgnore] public new virtual string Name { get; set; } = \"d\"; }\n"
                + "public abstract class AbstractBase { [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public abstract string Name { get; set; } }\n"
                + "public sealed class IgnoredAbstractOverride : AbstractBase { [XmlIgnore] public override string Name { get; set; } = \"d\"; }\n"
                + "public class IgnoredVirtualBase { [XmlRequired, XmlIgnore] public virtual string Name { get; set; } = \"n\"; }\n"
                + "public sealed class OverrideOfIgnored : IgnoredVirtualBase { public override string Name { get; set; } = \"d\"; }\n"
                + "public sealed class IgnoredOverrideOfIgnored : IgnoredVirtualBase { [XmlIgnore] public override string Name { get; set; } = \"d\"; }\n"
                + "public class IgnoredPlainBase { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"n\"; }\n"
                + "public sealed class NewOfIgnored : IgnoredPlainBase { public new string Name { get; set; } = \"d\"; }\n"
                + "public sealed class IgnoredNewOfIgnored : IgnoredPlainBase { [XmlIgnore] public new string Name { get; set; } = \"d\"; }"))
                .Should().Equal(
                    "Error XMLESS017 2:VirtualBase 'VirtualBase.Name" + WhenReading,
                    "Error XMLESS017 4:RenamedOverride 'RenamedOverride.Name" + WhenReading,
                    "Error XMLESS017 6:NewTypeOfVirtual 'NewTypeOfVirtual.Name" + WhenReading,
                    "Error XMLESS017 7:PlainBase 'PlainBase.Name" + WhenReading,
                    "Error XMLESS017 9:IgnoredNewMember 'IgnoredNewMember.Name" + WhenReading,
                    "Error XMLESS017 10:NewVirtualOverPlain 'NewVirtualOverPlain.Name" + WhenReading,
                    "Error XMLESS017 13:IgnoredVirtualBase 'IgnoredVirtualBase.Name" + Always,
                    "Error XMLESS017 16:IgnoredPlainBase 'IgnoredPlainBase.Name" + Always,
                    "Error XMLESS017 18:IgnoredNewOfIgnored 'IgnoredNewOfIgnored.Name" + Always);
        }

        [TestMethod]
        public async Task MembersTheBinderDoesNotSerialize_AreNotReported()
        {
            (await Analyze("public sealed class C\n{\n"
                + "    [XmlRequired, XmlIgnore] private string Hidden { get; set; } = \"h\";\n"
                + "    [XmlRequired, XmlIgnore] private string hidden = \"h\";\n"
                + "    [XmlRequired, XmlIgnore] public static string Shared { get; set; } = \"s\";\n"
                + "    [XmlRequired, XmlIgnore] public static string SharedField = \"s\";\n"
                + "    [XmlRequired, XmlIgnore] public const string Constant = \"c\";\n"
                + "    [XmlRequired, XmlIgnore] public string this[int index] { get => \"\"; set { } }\n"
                + "    [XmlRequired, XmlIgnore] public string Sink { set { } }\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public nint Handle { get; set; }\n"
                + "    public string Use() => Hidden + hidden;\n"
                + "}")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute] public List<string> Name { get; set; } = new();", DisplayName = "a complex type as an attribute")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public List<string> Name { get; set; } = new();", DisplayName = "a complex type as text")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlCData] public List<string> Name { get; set; } = new();", DisplayName = "a complex type as CDATA")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public string Name { get; set; } = \"\";", DisplayName = "mixed content that is not a collection")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<string> Name { get; set; } = new();", DisplayName = "mixed content that is a collection of something else")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute, XmlElement] public string Name { get; set; } = \"\";", DisplayName = "two placements")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(IsNullable = true)] public int Name { get; set; }", DisplayName = "IsNullable on a type that cannot be null")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement<int>(\"N\", IsNullable = true), XmlElement<string>(\"T\", IsNullable = false)] public object Name { get; set; } = \"\";", DisplayName = "IsNullable set to both values")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"\";\n[XmlAttribute] public List<string> Other { get; set; } = new();", DisplayName = "beside another member the binder refuses")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"\";\n[XmlText] public string Body { get; set; } = \"\";", DisplayName = "an element beside text")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public string Name { get; set; } = \"\";\n[XmlCData] public string Body { get; set; } = \"\";", DisplayName = "two text members")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> Name { get; set; } = new();\n[XmlMixed] public List<XmlMixedContentItem> Other { get; set; } = new();", DisplayName = "two members of mixed content")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> Name { get; set; } = new();\npublic string Other { get; set; } = \"\";", DisplayName = "mixed content beside an element")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> Name { get; set; } = new();\n[XmlText] public string Other { get; set; } = \"\";", DisplayName = "mixed content beside text")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"\";\n[XmlExtensionData] public XmlExtensionData? A { get; set; }\n[XmlExtensionData] public XmlExtensionData? B { get; set; }", DisplayName = "two members of extension data")]
        public async Task MembersTheBinderRefusesFirst_AreNotReported_WhenIgnoredWhenReading(string members)
        {
            // The binder refuses a member for its own attributes, and the type with it, before it binds any member, so a
            // member ignored when reading is never refused for being required.
            (await Analyze("public sealed class C\n{\n" + members + "\n}")).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlAttribute, XmlConverter<Joined>] public List<string> Name { get; set; } = new();", DisplayName = "a converter on the member")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlText] public Code? Name { get; set; }", DisplayName = "a converter on the type")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlMixed] public List<XmlMixedContentItem> Name { get; set; } = new();", DisplayName = "mixed content")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlElement(IsNullable = true)] public List<int> Name { get; set; } = new();", DisplayName = "IsNullable on a collection")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(IsNullable = true)] public List<int> Name { get; set; } = new();", DisplayName = "IsNullable on a wrapper")]
        [DataRow("[XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlArray(IsNullable = false)] public List<int> Name { get; set; } = new();", DisplayName = "IsNullable = false on a wrapper")]
        public async Task MembersWithASingleValueOrMixedContent_AreReported_WhenIgnoredWhenReading(string members)
        {
            // A converter makes a complex type one value, and a collection of mixed content items is what mixed content
            // is read into, so the binder reaches the member and refuses it for being required.
            (await Analyze(
                "public sealed class Joined : XmlConverter<List<string>> { public override List<string> Read(ref CloudNimble.Text.Xml.Utf8XmlReader reader, System.Type typeToConvert, CloudNimble.Text.Xml.XmlSerializerOptions options) => new(); public override void Write(CloudNimble.Text.Xml.Utf8XmlWriter writer, List<string> value, CloudNimble.Text.Xml.XmlSerializerOptions options) { } }\n"
                + "public sealed class CodeConverter : XmlConverter<Code> { public override Code Read(ref CloudNimble.Text.Xml.Utf8XmlReader reader, System.Type typeToConvert, CloudNimble.Text.Xml.XmlSerializerOptions options) => default; public override void Write(CloudNimble.Text.Xml.Utf8XmlWriter writer, Code value, CloudNimble.Text.Xml.XmlSerializerOptions options) { } }\n"
                + "[XmlConverter<CodeConverter>] public struct Code { public int Value { get; set; } }\n"
                + "public sealed class C\n{\n" + members + "\n}")).Should().Equal("Error XMLESS017 5:C 'C.Name" + WhenReading);
        }

        [TestMethod]
        public async Task NonPublicMembers_ThatAreIncluded_AreReported()
        {
            (await Analyze("public sealed class C\n{\n"
                + "    [XmlRequired, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading), XmlInclude] internal string Hidden { get; set; } = \"h\";\n"
                + "}")).Should().Equal("Error XMLESS017 2:C 'C.Hidden" + WhenReading);
        }

        [TestMethod]
        public async Task NotRequired_IsNotReported()
        {
            (await Analyze("public sealed class Fine\n{\n"
                + "    [XmlIgnore] public string? Always { get; set; }\n"
                + "    [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string? WhenReading { get; set; }\n"
                + "    public required string Read { get; set; }\n"
                + "}")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task Pragma_SuppressesTheDiagnostic()
        {
            // The diagnostic is on the type, so the directive encloses its name.
            (await Analyze("#pragma warning disable XMLESS017\npublic sealed class Bad { [XmlIgnore] public required string Name { get; set; } }\n#pragma warning restore XMLESS017")).Should().BeEmpty();
        }

        [TestMethod]
        public async Task SeverityTheProjectSets_IsUsed()
        {
            const string Bad = "public sealed class Bad { [XmlIgnore] public required string Name { get; set; } }";
            (await Analyze(Bad, severity: ReportDiagnostic.Warn)).Should().Equal("Warning XMLESS017 2:Bad 'Bad.Name" + Always);
            (await Analyze(Bad, severity: ReportDiagnostic.Suppress)).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("public sealed class Bag : List<string> { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"\"; }", DisplayName = "a collection")]
        [DataRow("public sealed class Map : Dictionary<string, int> { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"\"; }", DisplayName = "a dictionary")]
        [DataRow("public enum Kind { One }", DisplayName = "an enumeration")]
        [DataRow("public delegate void Handler();", DisplayName = "a delegate")]
        [DataRow("[XmlConverter<CvConverter>] public sealed class Cv { [XmlRequired, XmlIgnore] public string Name { get; set; } = \"\"; }\n"
            + "public sealed class CvConverter : XmlConverter<Cv> { public override Cv Read(ref CloudNimble.Text.Xml.Utf8XmlReader reader, System.Type typeToConvert, CloudNimble.Text.Xml.XmlSerializerOptions options) => new(); public override void Write(CloudNimble.Text.Xml.Utf8XmlWriter writer, Cv value, CloudNimble.Text.Xml.XmlSerializerOptions options) { } }", DisplayName = "a type with a converter")]
        public async Task TypesTheBinderDoesNotBindAsObjects_AreNotReported(string types)
        {
            // A collection, a dictionary and a type with a converter of its own are written by their converters, which
            // never bind the members.
            (await Analyze(types)).Should().BeEmpty();
        }

        [TestMethod]
        [DataRow("public sealed class Bad { [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required string Name { get; set; } }", DisplayName = "the required modifier")]
        [DataRow("public sealed class Bad { [XmlRequired] [XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public string Name { get; set; } = \"n\"; }", DisplayName = "the attribute")]
        [DataRow("public sealed class Bad { [XmlMixed, XmlIgnore(Condition = XmlIgnoreCondition.WhenReading)] public required List<XmlMixedContentItem> Name { get; set; } }", DisplayName = "mixed content")]
        public async Task WhenReading_OnARequiredMember_IsReported(string types)
        {
            // No context lists the type.
            (await Analyze(types)).Should().Equal("Error XMLESS017 2:Bad 'Bad.Name" + WhenReading);
        }

        [TestMethod]
        public async Task WithoutTheRuntimeLibrary_AttributesOfTheSameName_AreNotReported()
        {
            // A project may reference the analyzer without the library. Attributes of its own with the same names are
            // not the library's.
            var tree = CSharpSyntaxTree.ParseText(
                "public sealed class XmlRequiredAttribute : System.Attribute { }\n"
                + "public sealed class XmlIgnoreAttribute : System.Attribute { }\n"
                + "public sealed class C { [XmlRequired, XmlIgnore] public int Count { get; set; } }\n",
                new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("AnalyzerTests", [tree], GeneratorTestHost.PlatformOnlyReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            compilation.GetDiagnostics().Should().BeEmpty();
            (await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new RequiredMemberAnalyzer())).GetAnalyzerDiagnosticsAsync()).Should().BeEmpty();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Compiles <paramref name="types"/> and runs the analyzer on them.
        /// </summary>
        /// <param name="types">The types, starting on line 2.</param>
        /// <param name="header">Text before the source, such as a generated-code comment.</param>
        /// <param name="severity">The severity the project gives XMLESS017, or <see langword="null"/> for its default.</param>
        /// <returns>
        /// Each diagnostic as its severity, id, zero-based line, the source it points at, and its message, in the order
        /// of the source.
        /// </returns>
        private static async Task<List<string>> Analyze(string types, string header = "", ReportDiagnostic? severity = null)
        {
            var source = header + Head + types + "\n";
            var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
            var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
            if (severity is { } reported)
            {
                options = options.WithSpecificDiagnosticOptions([new KeyValuePair<string, ReportDiagnostic>("XMLESS017", reported)]);
            }

            var compilation = CSharpCompilation.Create("AnalyzerTests", [tree], GeneratorTestHost.MetadataReferences(), options);
            compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).Should().BeEmpty();
            var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new RequiredMemberAnalyzer())).GetAnalyzerDiagnosticsAsync();
            var offset = header.Count(character => character == '\n');
            return [.. diagnostics
                .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
                .ThenBy(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture), System.StringComparer.Ordinal)
                .Select(diagnostic => diagnostic.Severity + " " + diagnostic.Id + " "
                    + (diagnostic.Location.GetLineSpan().StartLinePosition.Line - offset) + ":" + source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
                    + " " + diagnostic.GetMessage(CultureInfo.InvariantCulture))];
        }

        #endregion

    }

}
