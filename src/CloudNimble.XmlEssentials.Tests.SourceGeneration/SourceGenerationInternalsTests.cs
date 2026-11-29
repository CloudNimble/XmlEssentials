using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using CloudNimble.XmlEssentials.SourceGeneration;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The internal members of the generators, each called with real Roslyn objects from a real compilation.
    /// </summary>
    [TestClass]
    public class SourceGenerationInternalsTests
    {

        #region Public Methods

        [TestMethod]
        public void ContextCollector_Build_ListsOnlyTheTypeArgumentOfAnAttributeThatHasOne()
        {
            // The library's XmlSerializableAttribute<T> is sealed, so every attribute matched as one names its type
            // as its own type argument. A compilation that declares an attribute of that name that is not sealed can
            // derive one with no type argument of its own; it names no type, and nothing is listed for it.
            var tree = CSharpSyntaxTree.ParseText("""
                namespace CloudNimble.Text.Xml.Serialization
                {
                    public class XmlSerializableAttribute<T> : System.Attribute { }
                    public sealed class ListedAttribute : XmlSerializableAttribute<int> { }
                    public abstract class XmlSerializerContext { }
                }

                namespace App
                {
                    public sealed class Item { public int Id { get; set; } }

                    [CloudNimble.Text.Xml.Serialization.Listed]
                    [CloudNimble.Text.Xml.Serialization.XmlSerializable<Item>]
                    public partial class AppXmlContext : CloudNimble.Text.Xml.Serialization.XmlSerializerContext { }
                }
                """, new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("OwnAttribute", [tree], GeneratorTestHost.PlatformOnlyReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var diagnostics = new List<Diagnostic>();

            var spec = ContextCollector.Build(compilation.GetTypeByMetadataName("App.AppXmlContext")!, KnownSymbols.Get(compilation), diagnostics);

            diagnostics.Should().BeEmpty();
            spec.Types.Select(type => type.ClrTypeName + " " + type.PropertyName).Should().Equal("global::App.Item Item");
        }

        [TestMethod]
        public void ContextCollector_GetContextType_ReportsWhatIsNotAPartialClassThatInheritsTheContext()
        {
            // The attribute provider passes only a class or a record, whose symbol is a named type. Anything else
            // is refused here as well, so the method holds without the provider.
            var tree = CSharpSyntaxTree.ParseText("""
                using CloudNimble.Text.Xml.Serialization;

                public sealed class Person
                {
                }

                internal partial class AppXmlContext : XmlSerializerContext
                {
                    public static void Method()
                    {
                    }
                }

                internal class Whole : XmlSerializerContext
                {
                    public Whole() : base(null) { }
                    public override XmlTypeInfo? GetTypeInfo(System.Type type) => null;
                }

                internal partial record Note;
                """, new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("Contexts", [tree], GeneratorTestHost.MetadataReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var model = compilation.GetSemanticModel(tree);
            var root = tree.GetRoot();
            Microsoft.CodeAnalysis.SyntaxNode Declaration(string name) => root.DescendantNodes().OfType<TypeDeclarationSyntax>().First(node => node.Identifier.ValueText == name);
            ISymbol Symbol(Microsoft.CodeAnalysis.SyntaxNode node) => model.GetDeclaredSymbol(node)!;
            var method = root.DescendantNodes().OfType<MethodDeclarationSyntax>().First();
            var diagnostics = new List<Diagnostic>();
            var known = KnownSymbols.Get(compilation);

            ContextCollector.GetContextType(Symbol(method), method, known, diagnostics, default).Should().BeNull("a method is no type");
            diagnostics.Should().BeEmpty();
            ContextCollector.GetContextType(Symbol(Declaration("AppXmlContext")), Declaration("AppXmlContext"), known, diagnostics, default)!.Name.Should().Be("AppXmlContext");
            diagnostics.Should().BeEmpty();
            ContextCollector.GetContextType(Symbol(Declaration("Whole")), Declaration("Whole"), known, diagnostics, default).Should().BeNull();
            ContextCollector.GetContextType(Symbol(Declaration("Note")), Declaration("Note"), known, diagnostics, default).Should().BeNull();
            diagnostics.Select(diagnostic => diagnostic.Id + ": " + diagnostic.GetMessage()).Should().Equal(
                "XMLESS001: 'Whole' must be a partial class that inherits XmlSerializerContext",
                "XMLESS001: 'Note' must be a partial class that inherits XmlSerializerContext");
            FluentActions.Invoking(() => ContextCollector.GetContextType(Symbol(Declaration("AppXmlContext")), Declaration("AppXmlContext"), known, diagnostics, new System.Threading.CancellationToken(true)))
                .Should().ThrowExactly<System.OperationCanceledException>();
            FluentActions.Invoking(() => SerializerGenerator.TransformContext(Symbol(Declaration("AppXmlContext")), Declaration("AppXmlContext"), known, new System.Threading.CancellationToken(true)))
                .Should().ThrowExactly<System.OperationCanceledException>();
        }

        [TestMethod]
        public void ContextEmitter_NamingPolicy_MapsEachKnownValue()
        {
            ContextEmitter.NamingPolicy(KnownNamingPolicy.Unspecified).Should().BeNull();
            ContextEmitter.NamingPolicy(KnownNamingPolicy.CamelCase).Should().Be("XmlNamingPolicy.CamelCase");
            ContextEmitter.NamingPolicy(KnownNamingPolicy.SnakeCaseLower).Should().Be("XmlNamingPolicy.SnakeCaseLower");
            ContextEmitter.NamingPolicy(KnownNamingPolicy.SnakeCaseUpper).Should().Be("XmlNamingPolicy.SnakeCaseUpper");
            ContextEmitter.NamingPolicy(KnownNamingPolicy.KebabCaseLower).Should().Be("XmlNamingPolicy.KebabCaseLower");
            ContextEmitter.NamingPolicy(KnownNamingPolicy.KebabCaseUpper).Should().Be("XmlNamingPolicy.KebabCaseUpper");
            ContextEmitter.NamingPolicy(KnownNamingPolicy.PascalCase).Should().Be("XmlNamingPolicy.PascalCase");
            ContextEmitter.NamingPolicy((KnownNamingPolicy)7).Should().BeNull();
            ContextEmitter.Escape("a\"b\\c").Should().Be("a\\\"b\\\\c");
        }

        [TestMethod]
        public void ContextSpec_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // The pipeline caches a context's spec and writes the context again only when the spec it gets next is
            // not equal to it. Each fact compares by value, the types item by item down to each member.
            static ContextSpec Make(string memberName = "Id") => new(
                "global::App.Ctx",
                "Ctx",
                "App",
                "public",
                GenerationMode.Default,
                new OptionsSpec(),
                new EquatableArray<TypeSpec>([new TypeSpec("global::App.Order", "Order", TypeSpecKind.Object, false, true, true, new EquatableArray<MemberSpec>([SampleMember(memberName)]))]));
            var value = Make();

            FactsEqualityMisses(
                value,
                Make(),
                ("ClrTypeName", value with { ClrTypeName = "global::App.Other" }),
                ("Name", value with { Name = "Other" }),
                ("Namespace", value with { Namespace = "Other" }),
                ("Accessibility", value with { Accessibility = "internal" }),
                ("GenerationMode", value with { GenerationMode = GenerationMode.Metadata }),
                ("Options", value with { Options = new OptionsSpec() with { WriteIndented = true } }),
                ("Types", value with { Types = EmptyTypes() }),
                ("a member of a type", Make("Number")),
                ("EmitInheritance", value with { EmitInheritance = true }))
                .Should().BeEmpty();
        }

        [TestMethod]
        public void ContextSpec_HintName_IsTheNamespaceAndTheName()
        {
            new ContextSpec("global::App.Ctx", "Ctx", "App", "public", GenerationMode.Default, new OptionsSpec(), EmptyTypes()).HintName.Should().Be("App.Ctx.g.cs");
            new ContextSpec("global::Ctx", "Ctx", "", "internal", GenerationMode.Default, new OptionsSpec(), EmptyTypes()).HintName.Should().Be("Ctx.g.cs");
        }

        [TestMethod]
        public void ConverterEmitter_WriteScalar_UsesTheWriterForEachBuiltInType()
        {
            // Each name a generated member may have for a scalar, the kind it is, and the call that writes it.
            (string Name, ScalarKind Kind, string Statement)[] scalars =
            [
                ("string", ScalarKind.String, "writer.WriteStringValue(v)"),
                ("global::System.String", ScalarKind.String, "writer.WriteStringValue(v)"),
                ("bool", ScalarKind.Boolean, "writer.WriteBooleanValue(v)"),
                ("global::System.Boolean", ScalarKind.Boolean, "writer.WriteBooleanValue(v)"),
                ("int", ScalarKind.Int32, "writer.WriteNumberValue(v)"),
                ("global::System.Int32", ScalarKind.Int32, "writer.WriteNumberValue(v)"),
                ("long", ScalarKind.Int64, "writer.WriteNumberValue(v)"),
                ("global::System.Int64", ScalarKind.Int64, "writer.WriteNumberValue(v)"),
                ("uint", ScalarKind.UInt32, "writer.WriteNumberValue(v)"),
                ("global::System.UInt32", ScalarKind.UInt32, "writer.WriteNumberValue(v)"),
                ("ulong", ScalarKind.UInt64, "writer.WriteNumberValue(v)"),
                ("global::System.UInt64", ScalarKind.UInt64, "writer.WriteNumberValue(v)"),
                ("float", ScalarKind.Single, "writer.WriteNumberValue(__Finite(v, options))"),
                ("global::System.Single", ScalarKind.Single, "writer.WriteNumberValue(__Finite(v, options))"),
                ("double", ScalarKind.Double, "writer.WriteNumberValue(__Finite(v, options))"),
                ("global::System.Double", ScalarKind.Double, "writer.WriteNumberValue(__Finite(v, options))"),
                ("decimal", ScalarKind.Decimal, "writer.WriteNumberValue(v)"),
                ("global::System.Decimal", ScalarKind.Decimal, "writer.WriteNumberValue(v)"),
                ("short", ScalarKind.Int16, "writer.WriteNumberValue((int)v)"),
                ("global::System.Int16", ScalarKind.Int16, "writer.WriteNumberValue((int)v)"),
                ("ushort", ScalarKind.UInt16, "writer.WriteNumberValue((uint)v)"),
                ("global::System.UInt16", ScalarKind.UInt16, "writer.WriteNumberValue((uint)v)"),
                ("byte", ScalarKind.Byte, "writer.WriteNumberValue((uint)v)"),
                ("global::System.Byte", ScalarKind.Byte, "writer.WriteNumberValue((uint)v)"),
                ("sbyte", ScalarKind.SByte, "writer.WriteNumberValue((int)v)"),
                ("global::System.SByte", ScalarKind.SByte, "writer.WriteNumberValue((int)v)"),
                ("global::System.DateTime", ScalarKind.DateTime, "writer.WriteStringValue(v)"),
                ("global::System.DateTimeOffset", ScalarKind.DateTimeOffset, "writer.WriteStringValue(v)"),
                ("global::System.DateOnly", ScalarKind.DateOnly, "writer.WriteStringValue(v)"),
                ("global::System.TimeOnly", ScalarKind.TimeOnly, "writer.WriteStringValue(v)"),
                ("global::System.TimeSpan", ScalarKind.TimeSpan, "writer.WriteStringValue(v)"),
                ("global::System.Guid", ScalarKind.Guid, "writer.WriteStringValue(v)"),
                ("Person", ScalarKind.None, "XmlMetadataServices.Write<Person>(writer, v, __GetInfo<Person>(options))"),
                ("global::System.Uri", ScalarKind.None, "XmlMetadataServices.Write<global::System.Uri>(writer, v, __GetInfo<global::System.Uri>(options))"),
            ];

            scalars.Select(scalar => (scalar.Name, ScalarKinds.OfName(scalar.Name), ConverterEmitter.WriteScalar("v", TypeRef.FromName(scalar.Name, false))))
                .Should().Equal(scalars);
            scalars.Where(scalar => ConverterEmitter.IsLeafScalar(scalar.Kind)).Select(scalar => scalar.Name).Should().Equal(scalars.Take(scalars.Length - 2).Select(scalar => scalar.Name));

            // The nullable form of a value type is written from its value; the member was tested for null before.
            new[] { TypeRef.FromName("int", true), TypeRef.FromName("global::System.DateOnly", true) }
                .Select(type => (type.Kind, type.ClrTypeName, ConverterEmitter.WriteScalar("v", type)))
                .Should().Equal(
                    (ScalarKind.Int32, "int?", "writer.WriteNumberValue(v.Value)"),
                    (ScalarKind.DateOnly, "global::System.DateOnly?", "writer.WriteStringValue(v.Value)"));
            ConverterEmitter.CanLeafTag("name", "").Should().BeTrue();
            ConverterEmitter.CanLeafTag("name", "urn:x").Should().BeFalse();
            ConverterEmitter.CanLeafTag("a:b", "").Should().BeFalse();
            ConverterEmitter.Utf8Tag("n", false).Should().Be("\"<n>\"u8");
            ConverterEmitter.Utf8Tag("n", true).Should().Be("\"</n>\"u8");
            ConverterEmitter.Escape("a\"b\\c").Should().Be("a\\\"b\\\\c");
        }

        [TestMethod]
        public void EquatableArray_Default_IsTheEmptyArray()
        {
            // A spec property of this type that nothing set holds the default, which must read as no items.
            var unset = default(EquatableArray<string>);
            var empty = new EquatableArray<string>([]);
            var one = new EquatableArray<string>(["a"]);
            (unset.Length, unset.Count(), unset.Equals(empty), empty.Equals(unset), unset.GetHashCode() == empty.GetHashCode(), unset.Equals(one), one.Equals(unset))
                .Should().Be((0, 0, true, true, true, false, false));
        }

        [TestMethod]
        public void EquatableArray_Equals_AndEnumerates()
        {
            var left = new EquatableArray<int>([1, 2]);
            var same = new EquatableArray<int>([1, 2]);
            var shorter = new EquatableArray<int>([1]);
            var different = new EquatableArray<int>([1, 3]);

            left.Equals(same).Should().BeTrue();
            left.Equals((object)same).Should().BeTrue();
            left.Equals(shorter).Should().BeFalse();
            left.Equals(different).Should().BeFalse();
            left.Equals((object)"no").Should().BeFalse();
            left.Length.Should().Be(2);
            left[0].Should().Be(1);
            left.GetHashCode().Should().Be(same.GetHashCode());

            var copy = new List<int>();
            foreach (var value in left)
            {
                copy.Add(value);
            }

            copy.Should().Equal(1, 2);
            ((System.Collections.IEnumerable)left).GetEnumerator().MoveNext().Should().BeTrue();

            var sameBuffer = new[] { 4, 5 };
            new EquatableArray<int>(sameBuffer).Equals(new EquatableArray<int>(sameBuffer)).Should().BeTrue();

            var empty = new EquatableArray<int>([]);
            empty.Equals(new EquatableArray<int>([])).Should().BeTrue();
            empty.Length.Should().Be(0);
            empty.GetHashCode().Should().Be(new EquatableArray<int>([]).GetHashCode());

            var longer = new EquatableArray<int>([1, 2, 3]);
            longer.Equals(new EquatableArray<int>([1, 2, 4])).Should().BeFalse();
            longer.Equals(new EquatableArray<int>([0, 2, 3])).Should().BeFalse();
        }

        [TestMethod]
        public void InterceptorSpec_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // The call sites are collected on every edit; an unchanged one must equal the one before so the
            // interceptors are not written again.
            static InterceptorSpec Make() => new(1, "data", true, "global::App.Order", "", "string", "global::App.Order?");
            var value = Make();

            (value.ContextTypeName, value.PropertyName).Should().Be(("", ""));
            FactsEqualityMisses(
                value,
                Make(),
                ("Version", value with { Version = 2 }),
                ("Data", value with { Data = "other" }),
                ("IsDeserialize", value with { IsDeserialize = false }),
                ("ValueTypeName", value with { ValueTypeName = "global::App.Other" }),
                ("InputModifier", value with { InputModifier = "ref " }),
                ("InputTypeName", value with { InputTypeName = "global::System.ReadOnlySpan<byte>" }),
                ("ReturnTypeName", value with { ReturnTypeName = "global::App.Order" }),
                ("ContextTypeName", value with { ContextTypeName = "global::App.Ctx" }),
                ("PropertyName", value with { PropertyName = "Order" }))
                .Should().BeEmpty();
        }

        [TestMethod]
        public void MemberSpec_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // A member is part of the spec the pipeline caches, so every fact the emitters read from it is part of
            // its equality, the details of a member generated from a schema too.
            static MemberSpec Make() => SampleMember("Name") with { Xsd = new XsdMemberDetails { Initializer = "[]" } };
            var value = Make();

            FactsEqualityMisses(
                value,
                Make(),
                ("ClrName", value with { ClrName = "Other" }),
                ("Type", value with { Type = TypeRef.FromName("int", false) }),
                ("Type, nullable", value with { Type = TypeRef.FromName("string", true) }),
                ("LocalName", value with { LocalName = "other" }),
                ("NamespaceUri", value with { NamespaceUri = "urn:x" }),
                ("IsAttribute", value with { IsAttribute = true }),
                ("IsText", value with { IsText = true }),
                ("IsCData", value with { IsCData = true }),
                ("IsCollection", value with { IsCollection = true }),
                ("IsWrapped", value with { IsWrapped = true }),
                ("ItemLocalName", value with { ItemLocalName = "item" }),
                ("ItemType", value with { ItemType = TypeRef.FromName("int", false) }),
                ("IsNillable", value with { IsNillable = true }),
                ("IsRequired", value with { IsRequired = true }),
                ("CanSet", value with { CanSet = false }),
                ("IgnoreCondition", value with { IgnoreCondition = MemberIgnoreCondition.FromOptions }),
                ("Order", value with { Order = 0 }),
                ("IsExtensionData", value with { IsExtensionData = true }),
                ("IsMixed", value with { IsMixed = true }),
                ("ConstructorParameter", value with { ConstructorParameter = "name" }),
                ("NeverNil", value with { NeverNil = true }),
                ("NullGetOwner", value with { NullGetOwner = "global::App.Order" }),
                ("Xsd, none", value with { Xsd = null }),
                ("Xsd, another detail", value with { Xsd = new XsdMemberDetails { Initializer = "new()" } }))
                .Should().BeEmpty();
        }

        [TestMethod]
        public void MetadataBuilder_BuildFromMembers_WritesExtensionDataAsOneValue_WhateverItsType()
        {
            // The schema parser never makes extension data a collection; a member that is both is still extension data.
            var extra = new MemberSpec("Extra", TypeRef.FromName("global::System.Collections.Generic.List<int>", false), "Extra", "", false, false, false, true, false, "", TypeRef.FromName("int", false), true, false, true, MemberIgnoreCondition.FromOptions, null, true, false);
            var metadata = MetadataBuilder.BuildFromMembers("global::T", [extra], isAbstract: true);
            metadata.Body.Should().Equal(
                "var objectInfo = new XmlObjectInfoValues<global::T>",
                "{",
                "    PropertyMetadataInitializer = static _ => new XmlPropertyInfoValues[]",
                "    {",
                "        __Property(\"Extra\", static (global::T obj) => obj.Extra, static (obj, value) => obj.Extra = value, new XmlExtensionDataAttribute()),",
                "    },",
                "};",
                "return XmlMetadataServices.CreateObjectInfo(options, objectInfo);");
            (metadata.HandlerSlot, metadata.Accessors.Length, metadata.UsesPropertyHelper).Should().Be((2, 0, true));
        }

        [TestMethod]
        public void MetadataBuilder_Identifier_DropsTheGlobalAliasAndReplacesWhatAnIdentifierCannotHold()
        {
            MetadataBuilder.Identifier("global::App.Pair<global::App.Item>").Should().Be("App_Pair_global__App_Item_");
            MetadataBuilder.Identifier("App.Name<int>").Should().Be("App_Name_int_");
        }

        [TestMethod]
        public void Naming_Convert_AppliesEachKnownPolicy()
        {
            Naming.Convert("FirstName", KnownNamingPolicy.Unspecified).Should().Be("FirstName");
            Naming.Convert("FirstName", KnownNamingPolicy.CamelCase).Should().Be("firstName");
            Naming.Convert("FirstName", KnownNamingPolicy.SnakeCaseLower).Should().Be("first_name");
            Naming.Convert("FirstName", KnownNamingPolicy.SnakeCaseUpper).Should().Be("FIRST_NAME");
            Naming.Convert("FirstName", KnownNamingPolicy.KebabCaseLower).Should().Be("first-name");
            Naming.Convert("FirstName", KnownNamingPolicy.KebabCaseUpper).Should().Be("FIRST-NAME");
            Naming.Convert("firstName", KnownNamingPolicy.PascalCase).Should().Be("FirstName");
            Naming.Convert("", KnownNamingPolicy.CamelCase).Should().Be("");
            Naming.Convert("", KnownNamingPolicy.PascalCase).Should().Be("");
            Naming.Convert("", KnownNamingPolicy.SnakeCaseLower).Should().Be("");
            Naming.Convert("already", KnownNamingPolicy.CamelCase).Should().Be("already");
            Naming.Convert("Already", KnownNamingPolicy.PascalCase).Should().Be("Already");
            Naming.Convert("HTTPServer", KnownNamingPolicy.SnakeCaseLower).Should().Be("http_server");
        }

        [TestMethod]
        public void Naming_IsXmlName_AndIsAsciiNcName()
        {
            Naming.IsXmlName("Name").Should().BeTrue();
            Naming.IsXmlName("").Should().BeFalse();
            Naming.IsXmlName("1bad").Should().BeFalse();
            Naming.IsXmlName("na me").Should().BeFalse();
            Naming.IsAsciiNcName("Name").Should().BeTrue();
            Naming.IsAsciiNcName("").Should().BeFalse();
            Naming.IsAsciiNcName(":name").Should().BeFalse();
            Naming.IsAsciiNcName("na:me").Should().BeFalse();
            Naming.IsAsciiNcName("näm").Should().BeFalse();
            Naming.IsAsciiNcName("na me").Should().BeFalse();
            Naming.NeedsSeparator('\0', 'A', 'b').Should().BeFalse();
            Naming.NeedsSeparator('a', 'B', 'c').Should().BeTrue();
            Naming.NeedsSeparator('A', 'B', 'c').Should().BeTrue();
            Naming.NeedsSeparator('A', 'B', 'C').Should().BeFalse();
        }

        [TestMethod]
        public void OptionsSpec_Equals_HoldsWhenEveryOptionIsEqual_AndNotWhenOneDiffers()
        {
            // Every option of [XmlSourceGenerationOptions] is written into the seed of the context, so a change to
            // any one of them must make the context's spec unequal to the one before.
            var value = new OptionsSpec();

            value.DefaultNamespace.Should().Be("");
            FactsEqualityMisses(
                value,
                new OptionsSpec(),
                ("AttributeNamingPolicy", value with { AttributeNamingPolicy = KnownNamingPolicy.CamelCase }),
                ("CharHandling", value with { CharHandling = 1 }),
                ("DefaultCollectionMapping", value with { DefaultCollectionMapping = CollectionMapping.Wrapped }),
                ("DefaultIgnoreCondition", value with { DefaultIgnoreCondition = MemberIgnoreCondition.WhenWritingNull }),
                ("DefaultNamespace", value with { DefaultNamespace = "urn:x" }),
                ("DefaultPropertyMapping", value with { DefaultPropertyMapping = PropertyMapping.Attribute }),
                ("ElementNamingPolicy", value with { ElementNamingPolicy = KnownNamingPolicy.KebabCaseLower }),
                ("EmitByteOrderMark", value with { EmitByteOrderMark = true }),
                ("EnumHandling", value with { EnumHandling = 1 }),
                ("HasSeed", value with { HasSeed = true }),
                ("IgnoreReadOnlyFields", value with { IgnoreReadOnlyFields = true }),
                ("IgnoreReadOnlyProperties", value with { IgnoreReadOnlyProperties = true }),
                ("IncludeFields", value with { IncludeFields = true }),
                ("MaxDepth", value with { MaxDepth = 8 }),
                ("MemberOrder", value with { MemberOrder = 1 }),
                ("OmitXmlDeclaration", value with { OmitXmlDeclaration = true }),
                ("PreferredObjectCreationHandling", value with { PreferredObjectCreationHandling = 1 }),
                ("PropertyNameCaseInsensitive", value with { PropertyNameCaseInsensitive = true }),
                ("PropertyNamingPolicy", value with { PropertyNamingPolicy = KnownNamingPolicy.SnakeCaseUpper }),
                ("RespectNullableAnnotations", value with { RespectNullableAnnotations = true }),
                ("UnknownTypeHandling", value with { UnknownTypeHandling = 1 }),
                ("UtcOffsetHandling", value with { UtcOffsetHandling = 1 }),
                ("WriteIndented", value with { WriteIndented = true }),
                ("XmlVersion", value with { XmlVersion = 1 }))
                .Should().BeEmpty();
        }

        [TestMethod]
        public void ScalarKinds_Of_FindsTheKindOfASymbol_AndNoneForWhatTheFastPathDoesNotWriteItself()
        {
            var compilation = CSharpCompilation.Create(
                "Kinds",
                [CSharpSyntaxTree.ParseText("public enum Kind { A } public class Holder { public int? Optional; } public class Int32 { } namespace Other { public class Guid { } }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            ITypeSymbol Special(SpecialType type) => compilation.GetSpecialType(type);
            ITypeSymbol Named(string name) => compilation.GetTypeByMetadataName(name)!;

            new (ITypeSymbol Type, ScalarKind Kind)[]
            {
                (Special(SpecialType.System_String), ScalarKind.String),
                (Special(SpecialType.System_Boolean), ScalarKind.Boolean),
                (Special(SpecialType.System_Byte), ScalarKind.Byte),
                (Special(SpecialType.System_SByte), ScalarKind.SByte),
                (Special(SpecialType.System_Int16), ScalarKind.Int16),
                (Special(SpecialType.System_UInt16), ScalarKind.UInt16),
                (Special(SpecialType.System_Int32), ScalarKind.Int32),
                (Special(SpecialType.System_UInt32), ScalarKind.UInt32),
                (Special(SpecialType.System_Int64), ScalarKind.Int64),
                (Special(SpecialType.System_UInt64), ScalarKind.UInt64),
                (Special(SpecialType.System_Single), ScalarKind.Single),
                (Special(SpecialType.System_Double), ScalarKind.Double),
                (Special(SpecialType.System_Decimal), ScalarKind.Decimal),
                (Special(SpecialType.System_DateTime), ScalarKind.DateTime),
                (Named("System.DateTimeOffset"), ScalarKind.DateTimeOffset),
                (Named("System.DateOnly"), ScalarKind.DateOnly),
                (Named("System.TimeOnly"), ScalarKind.TimeOnly),
                (Named("System.TimeSpan"), ScalarKind.TimeSpan),
                (Named("System.Guid"), ScalarKind.Guid),
                (Special(SpecialType.System_Char), ScalarKind.None),
                (Special(SpecialType.System_Object), ScalarKind.None),
                (Named("System.Uri"), ScalarKind.None),
                (Named("Kind"), ScalarKind.None),
                (Named("Holder"), ScalarKind.None),
                (((IFieldSymbol)Named("Holder").GetMembers("Optional")[0]).Type, ScalarKind.None),
                (Named("Int32"), ScalarKind.None),
                (Named("Other.Guid"), ScalarKind.None),
            }.Select(pair => (pair.Type.ToDisplayString(), ScalarKinds.Of(pair.Type))).Should().Equal(
                ("string", ScalarKind.String), ("bool", ScalarKind.Boolean), ("byte", ScalarKind.Byte), ("sbyte", ScalarKind.SByte),
                ("short", ScalarKind.Int16), ("ushort", ScalarKind.UInt16), ("int", ScalarKind.Int32), ("uint", ScalarKind.UInt32),
                ("long", ScalarKind.Int64), ("ulong", ScalarKind.UInt64), ("float", ScalarKind.Single), ("double", ScalarKind.Double),
                ("decimal", ScalarKind.Decimal), ("System.DateTime", ScalarKind.DateTime), ("System.DateTimeOffset", ScalarKind.DateTimeOffset),
                ("System.DateOnly", ScalarKind.DateOnly), ("System.TimeOnly", ScalarKind.TimeOnly), ("System.TimeSpan", ScalarKind.TimeSpan),
                ("System.Guid", ScalarKind.Guid), ("char", ScalarKind.None), ("object", ScalarKind.None), ("System.Uri", ScalarKind.None),
                ("Kind", ScalarKind.None), ("Holder", ScalarKind.None), ("int?", ScalarKind.None), ("Int32", ScalarKind.None), ("Other.Guid", ScalarKind.None));
        }

        [TestMethod]
        public void SerializerGenerator_InterceptorsAreEnabled_ReadsFeaturesAndGlobalOptions()
        {
            var parse = new CSharpParseOptions(LanguageVersion.Preview);
            var empty = new TestAnalyzerConfigOptionsProvider(TestAnalyzerConfigOptions.Empty, []);
            SerializerGenerator.InterceptorsAreEnabled(parse, empty).Should().BeFalse();

            var other = new TestAnalyzerConfigOptionsProvider(
                new TestAnalyzerConfigOptions(new Dictionary<string, string> { ["build_property.InterceptorsNamespaces"] = "Other.NS" }),
                []);
            SerializerGenerator.InterceptorsAreEnabled(parse, other).Should().BeFalse();

            var enabled = new TestAnalyzerConfigOptionsProvider(
                new TestAnalyzerConfigOptions(new Dictionary<string, string> { ["build_property.InterceptorsNamespaces"] = "CloudNimble.Text.Xml.Generated" }),
                []);
            SerializerGenerator.InterceptorsAreEnabled(parse, enabled).Should().BeTrue();

            var featured = parse.WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "CloudNimble.Text.Xml.Generated")]);
            SerializerGenerator.InterceptorsAreEnabled(featured, empty).Should().BeTrue();
        }

        [TestMethod]
        public void SerializerGenerator_TransformInvocation_RedirectsOnlyACallToSerializeOrDeserializeOnXmlSerializer()
        {
            // The syntax predicate passes only an invocation of a member access named Serialize or Deserialize.
            // Each other shape is refused here as well, so the method holds without the predicate.
            var tree = CSharpSyntaxTree.ParseText("""
                using CloudNimble.Text.Xml;

                public sealed class Person
                {
                }

                public static class Other
                {
                    public static string Serialize(Person person) => "";
                }

                public static class Use
                {
                    private static string Serialize(Person person) => "";

                    public static void Run(Person person, System.IO.Stream stream)
                    {
                        Serialize(person);
                        XmlSerializer.Serialize(person);
                        XmlSerializer.Missing(person);
                        Other.Serialize(person);
                        XmlSerializer.DeserializeAsync<Person>(stream);
                    }
                }
                """, new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("Calls", [tree], GeneratorTestHost.MetadataReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var model = compilation.GetSemanticModel(tree);
            var calls = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();

            SerializerGenerator.TransformInvocation(tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().First(), model, default).Should().BeNull();
            SerializerGenerator.TransformInvocation(calls[0], model, default).Should().BeNull("a call that names the method alone is no member access");
            var redirected = SerializerGenerator.TransformInvocation(calls[1], model, default)!.Value;
            (redirected.IsDeserialize, redirected.InputModifier, redirected.InputTypeName, redirected.ReturnTypeName).Should().Be((false, "", "global::Person", "string"));
            SerializerGenerator.TransformInvocation(calls[2], model, default).Should().BeNull("a call that binds to no method");
            SerializerGenerator.TransformInvocation(calls[3], model, default).Should().BeNull("a method of another type");
            SerializerGenerator.TransformInvocation(calls[4], model, default).Should().BeNull("a method of XmlSerializer that is neither Serialize nor Deserialize");
            FluentActions.Invoking(() => SerializerGenerator.TransformInvocation(calls[1], model, new System.Threading.CancellationToken(true)))
                .Should().ThrowExactly<System.OperationCanceledException>();
        }

        [TestMethod]
        public void SourceGenerationXElementExtensions_Attr_ReadsOnlyTheAttributeInNoNamespace()
        {
            // An attribute of the same local name in a namespace is another attribute, and xmlns declares a
            // namespace: neither is the attribute a schema gives.
            var root = XsdParser.ReadDocument("<root xmlns=\"urn:d\" xmlns:a=\"urn:a\" a:x=\"1\" a:y=\"2\" y=\"3\"/>");

            (root.Name.LocalName, root.Name.NamespaceName).Should().Be(("root", "urn:d"));
            new[] { root.Attr("x"), root.Attr("y"), root.Attr("xmlns"), root.Attr("missing") }.Should().Equal(null, "3", null, null);
        }

        [TestMethod]
        public void SourceGenerationXElementExtensions_DirectText_ReadsTheTextAndCDataOfTheElementItself()
        {
            // The text of an element inside is its own, not that of the element that holds it.
            var root = XsdParser.ReadDocument("<root>one <![CDATA[<two>]]><inner>nested</inner> three</root>");

            root.DirectText().Should().Be("one <two> three");
            root.Elements().Single().DirectText().Should().Be("nested");
            XsdParser.ReadDocument("<root><inner>nested</inner></root>").DirectText().Should().Be("");
        }

        [TestMethod]
        public void SourceGenerationXElementExtensions_QNameLookups_AnswerFalseForAnAttributeTheElementDoesNotHave()
        {
            var element = XsdParser.ReadDocument("<xs:element xmlns:xs=\"http://www.w3.org/2001/XMLSchema\" name=\"Row\" type=\"xs:int\"/>");

            (element.IsXsdReference("type"), element.HasUndeclaredPrefix("type")).Should().Be((true, false));
            (element.IsXsdReference("base"), element.HasUndeclaredPrefix("base")).Should().Be((false, false));
        }

        [TestMethod]
        [DataRow("<r xmlns:xs=\"" + XsdParser.Xs + "\"><e type=\"xs:int\"/></r>", true, false, DisplayName = "a prefix bound on the parent")]
        [DataRow("<r xmlns:xs=\"" + XsdParser.Xs + "\"><a><e type=\" xs:int \"/></a></r>", true, false, DisplayName = "a prefix bound on an ancestor, around whitespace")]
        [DataRow("<r xmlns:xs=\"urn:other\"><e xmlns:xs=\"" + XsdParser.Xs + "\" type=\"xs:int\"/></r>", true, false, DisplayName = "a prefix bound again on the element")]
        [DataRow("<r xmlns:xs=\"urn:other\"><e type=\"xs:int\"/></r>", false, false, DisplayName = "a prefix bound to another namespace")]
        [DataRow("<r><e type=\"p:int\"/></r>", false, true, DisplayName = "a prefix nothing binds")]
        [DataRow("<r xmlns=\"" + XsdParser.Xs + "\"><e type=\"int\"/></r>", true, false, DisplayName = "no prefix, in the default namespace")]
        [DataRow("<r xmlns=\"" + XsdParser.Xs + "\"><e xmlns=\"\" type=\"int\"/></r>", false, false, DisplayName = "no prefix, with the default namespace undeclared")]
        [DataRow("<r><e type=\"int\"/></r>", false, false, DisplayName = "no prefix, in no namespace")]
        [DataRow("<r xmlns=\"" + XsdParser.Xs + "\"><e type=\":int\"/></r>", true, false, DisplayName = "an empty prefix, read as none")]
        public void SourceGenerationXElementExtensions_QNameLookups_ResolveTheNameWithTheDeclarationsInScope(string document, bool isXsdReference, bool hasUndeclaredPrefix)
        {
            // A prefix means what the declarations in scope on the element say, and a name with no prefix is in the
            // default namespace in scope, or in no namespace when there is none (Namespaces in XML 1.0, 5 and 6.2).
            var element = XsdParser.ReadDocument(document).Descendants().Single(descendant => descendant.Name.LocalName == "e");

            (element.IsXsdReference("type"), element.HasUndeclaredPrefix("type")).Should().Be((isXsdReference, hasUndeclaredPrefix));
        }

        [TestMethod]
        public void SymbolHelpers_GetInt_ReadsAnArgumentOfEachTypeAnOptionEnumerationMayHave_AndNoOther()
        {
            // An enumeration argument arrives as its underlying type. The options are int and byte enumerations;
            // sbyte, short and ushort are the other underlying types that fit an int. A uint, a long or a char
            // is no option's type, so the fallback stands.
            var compilation = CSharpCompilation.Create(
                "Arguments",
                [CSharpSyntaxTree.ParseText("""
                    public enum Small : sbyte { A = -3 }
                    public enum Half : short { A = -300 }
                    public enum Wide : ushort { A = 60000 }
                    public sealed class OptionsAttribute : System.Attribute
                    {
                        public Small S { get; set; }
                        public Half H { get; set; }
                        public Wide W { get; set; }
                        public int I { get; set; }
                        public byte B { get; set; }
                        public uint U { get; set; }
                        public long L { get; set; }
                        public char C { get; set; }
                    }

                    [Options(S = Small.A, H = Half.A, W = Wide.A, I = 7, B = 200, U = 9, L = 10, C = 'x')]
                    public sealed class Holder
                    {
                    }
                    """)],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var attribute = compilation.GetTypeByMetadataName("Holder")!.GetAttributes()[0];

            new[] { "S", "H", "W", "I", "B", "U", "L", "C", "Missing" }.Select(name => SymbolHelpers.GetInt(attribute, name, -1))
                .Should().Equal(-3, -300, 60000, 7, 200, -1, -1, -1, -1);
            SymbolHelpers.GetNullableInt(attribute, "I").Should().Be(7);
            SymbolHelpers.GetNullableInt(attribute, "B").Should().BeNull("Order, the one argument read this way, is an int");
        }

        [TestMethod]
        public void SymbolHelpers_IsScalar_RecognizesBuiltInTypes()
        {
            var compilation = CSharpCompilation.Create(
                "Scalars",
                [CSharpSyntaxTree.ParseText("public enum Kind { A } public class Holder { public Kind Value; public int? Optional; public System.Uri? Link; public byte[] Data; }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            SymbolHelpers.IsScalar(compilation.GetSpecialType(SpecialType.System_Int32)).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetSpecialType(SpecialType.System_String)).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetSpecialType(SpecialType.System_Char)).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("System.Guid")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("System.Uri")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("System.Version")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("System.TimeSpan")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("System.Half")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("Kind")!).Should().BeTrue();
            SymbolHelpers.IsScalar(compilation.GetTypeByMetadataName("Holder")!).Should().BeFalse();
            var optional = (IFieldSymbol)compilation.GetTypeByMetadataName("Holder")!.GetMembers("Optional")[0];
            SymbolHelpers.UnwrapNullable(optional.Type).SpecialType.Should().Be(SpecialType.System_Int32);
            SymbolHelpers.IsScalar(optional.Type).Should().BeTrue();
            var parentCompilation = CSharpCompilation.Create(
                "Parents",
                [CSharpSyntaxTree.ParseText("public class Parent {} public class Child : Parent {}")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            SymbolHelpers.Inherits(parentCompilation.GetTypeByMetadataName("Child")!, parentCompilation.GetTypeByMetadataName("Parent")).Should().BeTrue();
            SymbolHelpers.Inherits(parentCompilation.GetTypeByMetadataName("Child")!, parentCompilation.GetSpecialType(SpecialType.System_String)).Should().BeFalse();
            var holder = compilation.GetTypeByMetadataName("Holder")!;
            SymbolHelpers.GetAttributes(holder, compilation.GetTypeByMetadataName("System.ObsoleteAttribute")).Should().BeEmpty();
            var rooted = CSharpCompilation.Create(
                "Rooted",
                [CSharpSyntaxTree.ParseText("using CloudNimble.Text.Xml.Serialization; [XmlRoot(ElementName = \"item\")] public class Named {} [XmlRoot(\"ctor\")] public class Ctor {}")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var named = rooted.GetTypeByMetadataName("Named")!;
            SymbolHelpers.GetAttributes(named, KnownSymbols.Get(rooted).RootAttribute).Should().HaveCount(1);
            SymbolHelpers.GetString(named.GetAttributes()[0], "ElementName").Should().Be("item");
            SymbolHelpers.GetString(named.GetAttributes()[0], "Missing").Should().BeNull();
            SymbolHelpers.GetConstructorString(rooted.GetTypeByMetadataName("Ctor")!.GetAttributes()[0], 0).Should().Be("ctor");
            SymbolHelpers.GetConstructorString(rooted.GetTypeByMetadataName("Ctor")!.GetAttributes()[0], 3).Should().BeNull();
        }

        [TestMethod]
        public void TypeGraphWalker_ConstructClosedDerived_LeavesOutADerivedTypeTheClosedTypeCannotGiveItsArguments()
        {
            // The compiler lists no such derived type for a closed type, so the check stands behind it.
            var compilation = CSharpCompilation.Create(
                "Boxes",
                [CSharpSyntaxTree.ParseText("public class Box<T> { } public sealed class Full<T> : Box<T> { } public sealed class Pair<A, B> : Box<A> { } public sealed class Other<T> { }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var intType = compilation.GetSpecialType(SpecialType.System_Int32);
            var boxOfInt = compilation.GetTypeByMetadataName("Box`1")!.Construct(intType);
            var full = compilation.GetTypeByMetadataName("Full`1")!;
            var pair = compilation.GetTypeByMetadataName("Pair`2")!;
            var other = compilation.GetTypeByMetadataName("Other`1")!;

            TypeGraphWalker.ConstructClosedDerived(boxOfInt, full, out var fullIsGeneric)!.ToDisplayString().Should().Be("Full<int>");
            fullIsGeneric.Should().BeTrue();
            TypeGraphWalker.ConstructClosedDerived(boxOfInt, full.ConstructUnboundGenericType(), out var unboundIsGeneric)!.ToDisplayString().Should().Be("Full<int>");
            unboundIsGeneric.Should().BeTrue();
            TypeGraphWalker.ConstructClosedDerived(boxOfInt, pair, out var pairIsGeneric).Should().BeNull("two type parameters cannot be given one argument");
            pairIsGeneric.Should().BeTrue();
            TypeGraphWalker.ConstructClosedDerived(boxOfInt, other, out _).Should().BeNull("a type that does not derive from the closed type");
        }

        [TestMethod]
        public void TypeGraphWalker_IsOpen_DetectsTypeParametersAndUnboundGenerics()
        {
            var compilation = CSharpCompilation.Create(
                "Open",
                [CSharpSyntaxTree.ParseText("public class Box<T> { public T[] Items; }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var box = compilation.GetTypeByMetadataName("Box`1")!;
            TypeGraphWalker.IsOpen(box).Should().BeTrue();
            TypeGraphWalker.IsOpen(box.TypeParameters[0]).Should().BeTrue();
            TypeGraphWalker.IsOpen(compilation.CreateArrayTypeSymbol(box.TypeParameters[0])).Should().BeTrue();
            TypeGraphWalker.IsOpen(compilation.GetSpecialType(SpecialType.System_Int32)).Should().BeFalse();
            var list = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!;
            TypeGraphWalker.IsOpen(list).Should().BeTrue();
            TypeGraphWalker.IsOpen(list.ConstructUnboundGenericType()).Should().BeTrue();
            TypeGraphWalker.IsOpen(list.Construct(compilation.GetSpecialType(SpecialType.System_Int32))).Should().BeFalse();

            var unsafeTree = CSharpSyntaxTree.ParseText(
                "unsafe class Holder { public int* P; public delegate*<void> F; public nint N; public nuint U; public int I; }",
                new CSharpParseOptions(LanguageVersion.Preview));
            var unsafeCompilation = CSharpCompilation.Create(
                "Pointers",
                [unsafeTree],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
            var pointer = ((IFieldSymbol)unsafeCompilation.GetTypeByMetadataName("Holder")!.GetMembers("P")[0]).Type;
            TypeGraphWalker.IsOpen(pointer).Should().BeFalse();
            new[] { "P", "F", "N", "U", "I" }.Select(name => TypeGraphWalker.IsUnsupported(((IFieldSymbol)unsafeCompilation.GetTypeByMetadataName("Holder")!.GetMembers(name)[0]).Type))
                .Should().Equal(true, true, true, true, false);
        }

        [TestMethod]
        public void TypeGraphWalker_Walk_WithNoHome_BuildsNoMetadataAndLeavesTheFastPathOn()
        {
            // A context always walks with its assembly. With none, there is nothing whose internals generated code
            // could reach, so no metadata is built and no member is kept from the fast path for its accessibility.
            var compilation = CSharpCompilation.Create(
                "Walk",
                [CSharpSyntaxTree.ParseText("public sealed class Item { public int Id { get; set; } }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var diagnostics = new List<Diagnostic>();

            var specs = TypeGraphWalker.Walk([(compilation.GetTypeByMetadataName("Item")!, "Item")], new OptionsSpec(), emitSerialization: true, diagnostics, KnownSymbols.Get(compilation));

            diagnostics.Should().BeEmpty();
            var id = new MemberSpec("Id", TypeRef.FromName("int", false), "Id", "", false, false, false, false, false, "", TypeRef.None, false, false, true, MemberIgnoreCondition.FromOptions, null, false, false);
            specs.Should().Equal(new TypeSpec("global::Item", "Item", TypeSpecKind.Object, false, true, true, new EquatableArray<MemberSpec>([id])) { FactoryArguments = new EquatableArray<string>([]), FastPath = true });
        }

        [TestMethod]
        public void TypeSpec_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // A type is part of the spec the pipeline caches: how its type info is made, its metadata and its
            // members all count, the arrays item by item.
            static TypeSpec Make() => new TypeSpec("global::App.Order", "Order", TypeSpecKind.Object, false, true, true, new EquatableArray<MemberSpec>([SampleMember("Id")]))
            {
                Factory = TypeInfoFactory.BuiltIn,
                FactoryArguments = new EquatableArray<string>(["int"]),
                FastPath = true,
                Metadata = new ObjectMetadata(new EquatableArray<string>(["return null!;"]), 0, new EquatableArray<string>([]), false),
                Mode = GenerationMode.Default,
            };
            var value = Make();

            FactsEqualityMisses(
                value,
                Make(),
                ("ClrTypeName", value with { ClrTypeName = "global::App.Other" }),
                ("PropertyName", value with { PropertyName = "Other" }),
                ("Kind", value with { Kind = TypeSpecKind.Collection }),
                ("IsValueType", value with { IsValueType = true }),
                ("IsNillable", value with { IsNillable = false }),
                ("EmitSerialization", value with { EmitSerialization = false }),
                ("Members", value with { Members = EmptyMembers() }),
                ("a member", value with { Members = new EquatableArray<MemberSpec>([SampleMember("Number")]) }),
                ("Factory", value with { Factory = TypeInfoFactory.Collection }),
                ("FactoryArguments", value with { FactoryArguments = new EquatableArray<string>(["long"]) }),
                ("FastPath", value with { FastPath = false }),
                ("Metadata, none", value with { Metadata = null }),
                ("Metadata, another body", value with { Metadata = new ObjectMetadata(new EquatableArray<string>(["return default!;"]), 0, new EquatableArray<string>([]), false) }),
                ("Mode", value with { Mode = GenerationMode.Serialization }))
                .Should().BeEmpty();
        }

        [TestMethod]
        public void TypeSpec_WithMode_TurnsTheFastPathAndTheMetadataOnAndOff()
        {
            var metadata = new ObjectMetadata(new EquatableArray<string>(["return null!;"]), 0, new EquatableArray<string>([]), false);
            var left = new TypeSpec("T", "TInfo", TypeSpecKind.Object, false, true, true, new EquatableArray<MemberSpec>([SampleMember("A")]))
            {
                Metadata = metadata,
                FastPath = true,
                Mode = GenerationMode.Metadata,
            };
            left.EmitMetadata.Should().BeTrue();
            (left with { Metadata = null }).EmitMetadata.Should().BeFalse();
            (left with { Mode = GenerationMode.Serialization }).EmitMetadata.Should().BeFalse();

            var metadataOnly = left.WithMode(GenerationMode.Metadata);
            metadataOnly.EmitSerialization.Should().BeFalse();
            metadataOnly.EmitMetadata.Should().BeTrue();
            metadataOnly.Equals(left).Should().BeFalse();

            var serializationOnly = left.WithMode(GenerationMode.Serialization);
            serializationOnly.EmitMetadata.Should().BeFalse();
            serializationOnly.Equals(left).Should().BeFalse();
        }

        [TestMethod]
        public void XmlTypeNameSymbols_Of_UsesSchemaNamesForBuiltInTypes()
        {
            var compilation = CSharpCompilation.Create(
                "Names",
                [CSharpSyntaxTree.ParseText("public class Marker { }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var known = KnownSymbols.Get(compilation);
            string Name(ITypeSymbol type) => XmlTypeNameSymbols.Of(type, known, out _);
            Name(compilation.GetSpecialType(SpecialType.System_Boolean)).Should().Be("boolean");
            Name(compilation.GetSpecialType(SpecialType.System_Byte)).Should().Be("unsignedByte");
            Name(compilation.GetSpecialType(SpecialType.System_Char)).Should().Be("char");
            Name(compilation.GetSpecialType(SpecialType.System_DateTime)).Should().Be("dateTime");
            Name(compilation.GetSpecialType(SpecialType.System_Decimal)).Should().Be("decimal");
            Name(compilation.GetSpecialType(SpecialType.System_Double)).Should().Be("double");
            Name(compilation.GetSpecialType(SpecialType.System_Int16)).Should().Be("short");
            Name(compilation.GetSpecialType(SpecialType.System_Int32)).Should().Be("int");
            Name(compilation.GetSpecialType(SpecialType.System_Int64)).Should().Be("long");
            Name(compilation.GetSpecialType(SpecialType.System_Object)).Should().Be("anyType");
            Name(compilation.GetSpecialType(SpecialType.System_SByte)).Should().Be("byte");
            Name(compilation.GetSpecialType(SpecialType.System_Single)).Should().Be("float");
            Name(compilation.GetSpecialType(SpecialType.System_String)).Should().Be("string");
            Name(compilation.GetSpecialType(SpecialType.System_UInt16)).Should().Be("unsignedShort");
            Name(compilation.GetSpecialType(SpecialType.System_UInt32)).Should().Be("unsignedInt");
            Name(compilation.GetSpecialType(SpecialType.System_UInt64)).Should().Be("unsignedLong");
            Name(compilation.GetTypeByMetadataName("System.DateOnly")!).Should().Be("dateOnly");
            Name(compilation.GetTypeByMetadataName("System.DateTimeOffset")!).Should().Be("dateTimeOffset");
            Name(compilation.GetTypeByMetadataName("System.Guid")!).Should().Be("guid");
            Name(compilation.GetTypeByMetadataName("System.TimeOnly")!).Should().Be("timeOnly");
            Name(compilation.CreateArrayTypeSymbol(compilation.GetSpecialType(SpecialType.System_Byte))).Should().Be("base64Binary");
            XmlTypeNameSymbols.ClrStyle(compilation.CreateArrayTypeSymbol(compilation.GetSpecialType(SpecialType.System_Int32))).Should().Be("ArrayOfInt32");
            var list = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!
                .Construct(compilation.GetSpecialType(SpecialType.System_Int32));
            XmlTypeNameSymbols.ClrStyle(list).Should().Be("ListOfInt32");
            XmlTypeNameSymbols.MakePascal("int").Should().Be("Int");
            XmlTypeNameSymbols.MakePascal("a-b").Should().Be("Ab");
            XmlTypeNameSymbols.ElementName(compilation.GetSpecialType(SpecialType.System_Int32), KnownNamingPolicy.CamelCase, known).Should().Be("int");
        }

        [TestMethod]
        public void XsdAlternative_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // A namespace of null (the default in scope) and an empty one (no namespace) are different elements.
            static XsdAlternative Make() => new("item", "urn:x", "global::App.Item", "Item");
            var value = Make();

            Make().Equals(null).Should().BeFalse();
            FactsEqualityMisses<XsdAlternative>(
                value,
                Make(),
                ("Name", value with { Name = "other" }),
                ("Namespace, another", value with { Namespace = "urn:y" }),
                ("Namespace, none", value with { Namespace = "" }),
                ("Namespace, the default", value with { Namespace = null }),
                ("ClrTypeName", value with { ClrTypeName = "int" }),
                ("TypeName", value with { TypeName = null }),
                ("AnonymousBase", value with { AnonymousBase = "Shape" }))
                .Should().BeEmpty();
            (Make().NearestNamedType, (Make() with { TypeName = null, AnonymousBase = "Shape" }).NearestNamedType, (Make() with { TypeName = null }).NearestNamedType)
                .Should().Be(("Item", "Shape", (string?)null));
            (new XsdAlternative("item", "", "int", null) == new XsdAlternative("item", null, "int", null)).Should().BeFalse();
        }

        [TestMethod]
        public void XsdAttributeSyntax_ToExpression_WritesConstructorArgumentsAndProperties()
        {
            var element = new XsdAttributeSyntax("XmlElement").Argument("item").Namespace("urn:x");
            element.ToAttribute().Should().Be("XmlElement(\"item\", Namespace = \"urn:x\")");
            element.ToExpression().Should().Be("new XmlElementAttribute(\"item\") { Namespace = \"urn:x\" }");

            var generic = new XsdAttributeSyntax("XmlArrayItem", "int").Argument("n");
            generic.ToAttribute().Should().Be("XmlArrayItem<int>(\"n\")");
            generic.ToExpression().Should().Be("new XmlArrayItemAttribute<int>(\"n\")");

            var two = new XsdAttributeSyntax("XmlElement").Argument("item");
            two.Properties.Add(new("Namespace", "\"urn:x\""));
            two.Properties.Add(new("Order", "1"));
            two.ToExpression().Should().Be("new XmlElementAttribute(\"item\") { Namespace = \"urn:x\", Order = 1 }");
            two.ToAttribute().Should().Be("XmlElement(\"item\", Namespace = \"urn:x\", Order = 1)");

            new XsdAttributeSyntax("XmlIgnore").ToAttribute().Should().Be("XmlIgnore");
            new XsdAttributeSyntax("XmlElement").Namespace(null).ToExpression().Should().Be("new XmlElementAttribute()");
        }

        [TestMethod]
        public void XsdBuiltInTypes_ClrTypeOf_MapsEveryBuiltInTypeOfXmlSchema_AndNothingElse()
        {
            // The mapping of spec 11: every type XML Schema Part 2 defines (3.2, 3.3, and the 1.1 additions), and
            // the CLR type a member of it has.
            var expected = new Dictionary<string, string>
            {
                ["anySimpleType"] = "string", ["anyAtomicType"] = "string", ["anyType"] = "string",
                ["string"] = "string", ["boolean"] = "bool", ["decimal"] = "decimal", ["float"] = "float", ["double"] = "double",
                ["duration"] = "global::System.TimeSpan", ["dateTime"] = "global::System.DateTime", ["time"] = "global::System.TimeOnly",
                ["date"] = "global::System.DateOnly", ["gYearMonth"] = "string", ["gYear"] = "string", ["gMonthDay"] = "string",
                ["gDay"] = "string", ["gMonth"] = "string", ["hexBinary"] = "string", ["base64Binary"] = "byte[]",
                ["anyURI"] = "global::System.Uri", ["QName"] = "string", ["NOTATION"] = "string",
                ["normalizedString"] = "string", ["token"] = "string", ["language"] = "string", ["NMTOKEN"] = "string",
                ["NMTOKENS"] = "string", ["Name"] = "string", ["NCName"] = "string", ["ID"] = "string", ["IDREF"] = "string",
                ["IDREFS"] = "string", ["ENTITY"] = "string", ["ENTITIES"] = "string", ["integer"] = "int",
                ["nonPositiveInteger"] = "string", ["negativeInteger"] = "string", ["long"] = "long", ["int"] = "int",
                ["short"] = "short", ["byte"] = "sbyte", ["nonNegativeInteger"] = "string", ["unsignedLong"] = "ulong",
                ["unsignedInt"] = "uint", ["unsignedShort"] = "ushort", ["unsignedByte"] = "byte", ["positiveInteger"] = "string",
                ["dateTimeStamp"] = "string", ["yearMonthDuration"] = "string", ["dayTimeDuration"] = "string",
            };

            expected.Keys.Select(name => (name, XsdBuiltInTypes.ClrTypeOf(name))).Should().Equal(expected.Select(pair => (pair.Key, (string?)pair.Value)));
            XsdBuiltInTypes.ClrTypeOf("integre").Should().BeNull();
        }

        [TestMethod]
        public void XsdFileInput_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // The schema files are collected on every edit; an unchanged file must equal the one before so its types
            // are not generated again. A file that could not be read has no text, which is not an empty text.
            static XsdFileInput Make() => new("a.xsd", "<xs:schema/>", "App", "Ctx");
            var value = Make();

            FactsEqualityMisses(
                value,
                Make(),
                ("Path", value with { Path = "b.xsd" }),
                ("Text", value with { Text = "<xs:schema></xs:schema>" }),
                ("Text, unread", value with { Text = null }),
                ("NamespaceName", value with { NamespaceName = "Other" }),
                ("ContextName", value with { ContextName = "Other" }))
                .Should().BeEmpty();
            (new XsdFileInput("a.xsd", null, "", "") == new XsdFileInput("a.xsd", "", "", "")).Should().BeFalse();
        }

        [TestMethod]
        public void XsdMemberDetails_Equals_HoldsWhenEveryFactIsEqual_AndNotWhenOneDiffers()
        {
            // No choices (one element) and an empty list of choices are different facts, and the choices compare
            // item by item in order.
            static XsdMemberDetails Make() => new()
            {
                Choices = new EquatableArray<XsdAlternative>([new XsdAlternative("a", "", "int", null), new XsdAlternative("b", "", "string", null)]),
                HasGeneratedName = true,
                Initializer = "[]",
                IsUnqualified = true,
                ItemNamespace = "urn:x",
            };
            var value = Make();

            Make().Equals(null).Should().BeFalse();
            FactsEqualityMisses<XsdMemberDetails>(
                value,
                Make(),
                ("Choices, none", value with { Choices = null }),
                ("Choices, empty", value with { Choices = new EquatableArray<XsdAlternative>([]) }),
                ("Choices, another order", value with { Choices = new EquatableArray<XsdAlternative>([new XsdAlternative("b", "", "string", null), new XsdAlternative("a", "", "int", null)]) }),
                ("HasGeneratedName", value with { HasGeneratedName = false }),
                ("Initializer", value with { Initializer = "" }),
                ("IsUnqualified", value with { IsUnqualified = false }),
                ("ItemNamespace, none", value with { ItemNamespace = "" }),
                ("ItemNamespace, the default", value with { ItemNamespace = null }))
                .Should().BeEmpty();
            (new XsdMemberDetails() == new XsdMemberDetails { Choices = new EquatableArray<XsdAlternative>([]) }).Should().BeFalse();
        }

        [TestMethod]
        public void XsdParser_BindAttributeGroup_OfAReferenceWithNoRef_FindsNoGroup()
        {
            // A reference with no ref is reported and removed as the file is read. Given one, nothing is bound.
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            var members = new List<MemberSpec>();
            var text = "<xs:attributeGroup xmlns:xs=\"" + XsdParser.Xs + "\"/>";

            XsdParser.BindAttributeGroup(ReadSchema(text), "Row", bind, members, []);

            // With no ref to point at, the diagnostic points at the reference.
            members.Should().BeEmpty();
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, [new TestAdditionalText("row.xsd", text)]).Should().Equal(
                "Warning XMLESS018: The attribute group '' that 'Row' refers to is not in the schema, so its attributes are not generated. @ row.xsd(0,1)-(0,18) xs:attributeGroup");
        }

        [TestMethod]
        public void XsdParser_BindCompositor_TakesNoElementOfAnotherNamespaceForAParticle()
        {
            // Elements of other namespaces are reported and removed as the file is read, so a compositor holds none.
            // Given one, it is not a particle: it neither makes a choice of one element a choice nor a repeating
            // sequence of one element a group of several.
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            var choice = new List<MemberSpec>();
            var sequence = new List<MemberSpec>();

            XsdParser.BindCompositor(XsdParser.ReadDocument("<xs:choice xmlns:xs=\"" + XsdParser.Xs + "\" xmlns:o=\"urn:other\"><o:note/><xs:element name=\"Only\" type=\"xs:string\"/></xs:choice>"), "Row", bind, choice, false, false, []);
            XsdParser.BindCompositor(XsdParser.ReadDocument("<xs:sequence xmlns:xs=\"" + XsdParser.Xs + "\" xmlns:o=\"urn:other\" maxOccurs=\"unbounded\"><o:note/><xs:element name=\"Line\" type=\"xs:string\"/></xs:sequence>"), "Row", bind, sequence, false, false, []);

            diagnostics.Should().BeEmpty();
            choice.Select(member => member.ClrName + " " + member.ClrTypeName + " " + member.IsRequired).Should().Equal("Only string True");
            sequence.Select(member => member.ClrName + " " + member.ClrTypeName + " " + member.IsRequired).Should().Equal("Line global::System.Collections.Generic.List<string> True");
        }

        [TestMethod]
        public void XsdParser_BindGroup_OfAReferenceWithNoRef_FindsNoGroup_AndInAGroupBindsOnlyItsCompositor()
        {
            // A reference with no ref, and an element of another namespace, are reported and removed as the file is
            // read. Given a reference with no ref, nothing is bound; given a group that holds a foreign element
            // besides its compositor, only the compositor is bound.
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            bind.Groups["Ids"] = XsdParser.ReadDocument("<xs:group xmlns:xs=\"" + XsdParser.Xs + "\" xmlns:o=\"urn:other\" name=\"Ids\"><o:note/><xs:sequence><xs:element name=\"Id\" type=\"xs:int\"/></xs:sequence></xs:group>");
            var missing = new List<MemberSpec>();
            var found = new List<MemberSpec>();

            var text = "<xs:group xmlns:xs=\"" + XsdParser.Xs + "\"/>";
            XsdParser.BindGroup(ReadSchema(text), "Row", bind, missing, false, false, []);
            XsdParser.BindGroup(XsdParser.ReadDocument("<xs:group xmlns:xs=\"" + XsdParser.Xs + "\" ref=\"Ids\"/>"), "Row", bind, found, false, false, []);

            // With no ref to point at, the diagnostic points at the reference.
            missing.Should().BeEmpty();
            found.Select(member => member.ClrName + " " + member.ClrTypeName).Should().Equal("Id int");
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, [new TestAdditionalText("row.xsd", text)]).Should().Equal(
                "Warning XMLESS018: The group '' that 'Row' refers to is not in the schema, so its elements are not generated. @ row.xsd(0,1)-(0,9) xs:group");
        }

        [TestMethod]
        public void XsdParser_BindPreconditions_RefuseAParticleOrAttributeWithNoNameAndAnOccurrenceThatIsNoNumber()
        {
            // What has no name, and an occurrence that is not a number, are reported and removed as each file is
            // read, so nothing that binds them meets one.
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            var members = new List<MemberSpec>();

            XsdParser.TryResolveElement(new XElement(XName.Get("element", XsdParser.Xs)), "Row", bind, out var name, out _, out var isReference).Should().BeFalse();
            (name, isReference).Should().Be(("", false));
            XsdParser.BindAttribute(new XElement(XName.Get("attribute", XsdParser.Xs)), bind, members);
            members.Should().BeEmpty();
            diagnostics.Should().BeEmpty();

            XsdParser.Repeats(new XElement(XName.Get("element", XsdParser.Xs), new XAttribute("maxOccurs", "many"))).Should().BeFalse();
        }

        [TestMethod]
        public void XsdParser_Build_PutsAFileThatNamesNoNamespaceInTheDefaultNamespace()
        {
            // The pipeline always gives a file a namespace (its metadata, the root namespace, or the default).
            // Build still has the default of its own for an input that names none.
            const string schema = "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"><xs:element name=\"Root\"><xs:complexType><xs:sequence><xs:element name=\"Id\" type=\"xs:string\"/></xs:sequence></xs:complexType></xs:element></xs:schema>";
            var diagnostics = new List<Diagnostic>();

            var (pocos, contexts) = XsdParser.Build([new XsdFileInput("root.xsd", schema, " ", "")], diagnostics);

            diagnostics.Should().BeEmpty();
            pocos.ConvertAll(poco => poco.Hint).Should().Equal("XmlEssentials.Generated.Root.g.cs");
            contexts.ConvertAll(context => context.ClrTypeName + "|" + context.Namespace).Should().Equal("global::XmlEssentials.Generated.RootXmlContext|XmlEssentials.Generated");
        }

        [TestMethod]
        public void XsdParser_InvalidConstruct_UnderAnElementOfAnotherNamespace_JudgesTheConstructAsLocal()
        {
            // Only the children of xs:schema and xs:redefine are global, and the parser only looks inside elements of
            // the XML Schema namespace. A schema element of another namespace holds no global declarations.
            var element = new XElement(XName.Get("element", XsdParser.Xs));

            XsdParser.InvalidConstruct(element, new XElement(XName.Get("schema", "urn:other")), "Row", "row.xsd")
                .Should().Be(((XObject)element, "The xs:element in 'Row' has no name and no ref, so it is not generated."));
            XsdParser.InvalidConstruct(element, new XElement(XName.Get("schema", XsdParser.Xs)), "Row", "row.xsd")
                .Should().Be(((XObject)element, "A global xs:element in 'row.xsd' has no name, so it is not generated."));
        }

        [TestMethod]
        public void XsdParser_MapSimpleType_OfARestrictionThatHoldsAForeignElement_MapsItsOwnSimpleType()
        {
            // Elements of other namespaces are reported and removed as the file is read. Given one before the simple
            // type of a restriction, the simple type is still the one that is mapped.
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            var simpleType = XsdParser.ReadDocument("<xs:simpleType xmlns:xs=\"" + XsdParser.Xs + "\" xmlns:o=\"urn:other\"><xs:restriction><o:note/><xs:simpleType><xs:restriction base=\"xs:int\"/></xs:simpleType></xs:restriction></xs:simpleType>");

            XsdParser.MapSimpleType(simpleType, bind, []).Should().Be("int");
            diagnostics.Should().BeEmpty();
        }

        [TestMethod]
        public void XsdParser_MemberAttributes_OfAWrappedListWithNoSchemaDetails_PutsTheItemsInNoNamespaceOfTheirOwn()
        {
            // Every wrapped list the parser makes has the details of its schema, which say the namespace of its items.
            // A member without them is still written as a wrapper and its items.
            var member = new MemberSpec("Tags", TypeRef.FromName("global::System.Collections.Generic.List<string>", false), "Tags", "", false, false, false, true, true, "Tag", TypeRef.FromName("string", false), false, true, true, MemberIgnoreCondition.FromOptions, null, false, false);

            XsdParser.MemberAttributes(member).Select(attribute => attribute.ToAttribute()).Should().Equal("XmlArray(\"Tags\")", "XmlArrayItem(\"Tag\")");
        }

        [TestMethod]
        public void XsdParser_ReadDocument_OfADocumentWithNoElement_ThrowsTheReadersException()
        {
            foreach (var text in new[] { "", "<?xml version=\"1.0\"?>", "<?editor fold?>", "<!-- none -->" })
            {
                // The type is named, not referenced.
                var thrown = FluentActions.Invoking(() => XsdParser.ReadDocument(text)).Should().Throw<System.Exception>().Which;
                (thrown.GetType().FullName, thrown.Message).Should().Be(("System.Xml.XmlException", "Root element is missing."));
            }
        }

        [TestMethod]
        public void XsdParser_ReadDocument_RefusesADocumentTypeDeclaration()
        {
            // Build refuses a file that holds a DTD before it is read. The reader refuses one as well.
            var thrown = FluentActions.Invoking(() => XsdParser.ReadDocument("<!DOCTYPE r><r/>")).Should().Throw<System.Exception>().Which;

            (thrown.GetType().FullName, thrown.Message).Should().Be(("System.Xml.XmlException", "For security reasons DTD is prohibited in this XML document. To enable DTD processing set the DtdProcessing property on XmlReaderSettings to Parse and pass the settings into XmlReader.Create method."));
        }

        [TestMethod]
        public void XsdParser_TryCollectElements_OfAGroupReferenceWithNoRef_TakesItForTheGroupWithNoName()
        {
            // A reference with no ref, and a global group with no name, are both reported and removed as the file is
            // read. Given a reference with no ref, it stands for the group named '': with none, the compositor is
            // not one member; with one, its elements are collected.
            var reference = "<xs:sequence xmlns:xs=\"" + XsdParser.Xs + "\" maxOccurs=\"unbounded\"><xs:group/></xs:sequence>";
            var diagnostics = new List<Diagnostic>();
            var bind = new XsdBindContext("App", "row.xsd", "", [], [], [], [], diagnostics);
            var none = new List<(XElement Particle, string Name, XElement Declaration, bool IsReference)>();
            var some = new List<(XElement Particle, string Name, XElement Declaration, bool IsReference)>();

            XsdParser.TryCollectElements(XsdParser.ReadDocument(reference), "Row", bind, none, true, []).Should().BeFalse();
            bind.Groups[""] = XsdParser.ReadDocument("<xs:group xmlns:xs=\"" + XsdParser.Xs + "\"><xs:sequence><xs:element name=\"Id\" type=\"xs:int\"/></xs:sequence></xs:group>");
            var groups = new HashSet<string>();
            XsdParser.TryCollectElements(XsdParser.ReadDocument(reference), "Row", bind, some, true, groups).Should().BeTrue();

            none.Should().BeEmpty();
            some.Select(element => element.Name).Should().Equal("Id");
            groups.Should().BeEmpty();
            diagnostics.Should().BeEmpty();
        }

        [TestMethod]
        public void XsdSource_GetLocation_OfANodeThatIsNotInADocumentReadFromAFile_Throws()
        {
            // Every diagnostic is reported while its node is in the document the parser read from the file, which
            // holds the source. A node removed from it, or in a document made some other way, has no place in a file.
            var detached = new XElement(XName.Get("element", XsdParser.Xs));
            var unread = new XElement(XName.Get("group", XsdParser.Xs));
            _ = new XDocument(unread);

            FluentActions.Invoking(() => detached.GetLocation()).Should().Throw<System.InvalidOperationException>()
                .Which.Message.Should().Be("The schema node '<element xmlns=\"http://www.w3.org/2001/XMLSchema\" />' is in no document.");
            FluentActions.Invoking(() => unread.GetLocation()).Should().Throw<System.InvalidOperationException>()
                .Which.Message.Should().Be("The schema node '<group xmlns=\"http://www.w3.org/2001/XMLSchema\" />' is in a document that was not read from a schema file.");
        }

        [TestMethod]
        public void XsdSource_Locate_OfANodeReadWithoutItsLineInformation_Throws()
        {
            // The parser reads every document with its line information, which is what a location is made from.
            var element = new XElement(XName.Get("attribute", XsdParser.Xs));
            var document = new XDocument(element);
            document.AddAnnotation(new XsdSource("row.xsd", "<xs:attribute xmlns:xs=\"" + XsdParser.Xs + "\"/>"));

            FluentActions.Invoking(() => element.GetLocation()).Should().Throw<System.InvalidOperationException>()
                .Which.Message.Should().Be("The schema node '<attribute xmlns=\"http://www.w3.org/2001/XMLSchema\" />' was read without its line information.");
        }

        #endregion

        #region Private Methods

        private static EquatableArray<MemberSpec> EmptyMembers()
        {
            return new EquatableArray<MemberSpec>([]);
        }

        private static EquatableArray<TypeSpec> EmptyTypes()
        {
            return new EquatableArray<TypeSpec>([]);
        }

        /// <summary>
        /// Returns what the equality of a value fails to see: <c>copy</c> when an equal copy made separately is not
        /// equal to it or hashes differently, and the name of each change the value is still equal to.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="copy">A value made from the same facts, with arrays of its own.</param>
        /// <param name="changes">The value with one fact changed, each named for the fact.</param>
        /// <returns>The names of the facts equality misses; empty when it sees all of them.</returns>
        private static List<string> FactsEqualityMisses<T>(T value, T copy, params (string Fact, T Changed)[] changes)
            where T : System.IEquatable<T>
        {
            var misses = new List<string>();
            if (!value.Equals(copy) || !value.Equals((object?)copy) || value.GetHashCode() != copy.GetHashCode())
            {
                misses.Add("copy");
            }

            foreach (var (fact, changed) in changes)
            {
                if (value.Equals(changed) || changed.Equals(value) || value.Equals((object?)changed))
                {
                    misses.Add(fact);
                }
            }

            return misses;
        }

        /// <summary>
        /// Reads a schema document as the parser reads a file named <c>row.xsd</c>, with its source, so a diagnostic
        /// about a node of it has a location.
        /// </summary>
        /// <param name="text">The text of the document.</param>
        /// <returns>The document element.</returns>
        private static XElement ReadSchema(string text)
        {
            var root = XsdParser.ReadDocument(text);
            root.Document!.AddAnnotation(new XsdSource("row.xsd", text));
            return root;
        }

        private static MemberSpec SampleMember(string name)
        {
            return new MemberSpec(name, TypeRef.FromName("string", false), name, "", false, false, false, false, false, "", TypeRef.None, false, false, true, MemberIgnoreCondition.Never, null, false, false);
        }

        #endregion

    }

}
