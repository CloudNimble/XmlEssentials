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
        public void ContextCollector_GetContextType_OfAPartialClassThatInheritsTheContext_IsThatClass()
        {
            var (known, symbol, node) = ContextDeclarations();
            var context = node("AppXmlContext");
            var diagnostics = new List<Diagnostic>();

            ContextCollector.GetContextType(symbol(context), context, known, diagnostics, default)!.ToDisplayString().Should().Be("AppXmlContext");
            diagnostics.Should().BeEmpty();
        }

        [TestMethod]
        public void ContextCollector_GetContextType_ReportsXMLESS0100AtAClassThatIsNotPartial_AndAtARecord()
        {
            var (known, symbol, node) = ContextDeclarations();
            var diagnostics = new List<Diagnostic>();

            ContextCollector.GetContextType(symbol(node("Whole")), node("Whole"), known, diagnostics, default).Should().BeNull();
            ContextCollector.GetContextType(symbol(node("Note")), node("Note"), known, diagnostics, default).Should().BeNull();
            diagnostics.Select(diagnostic => GeneratorTestHost.Describe(diagnostic)).Should().Equal(
                "Error XMLESS0100: 'Whole' is not a partial class that inherits XmlSerializerContext. Declare it as one. @ (10,15)-(10,20) Whole",
                "Error XMLESS0100: 'Note' is not a partial class that inherits XmlSerializerContext. Declare it as one. @ (16,24)-(16,28) Note");
        }

        [TestMethod]
        public void ContextCollector_GetContextType_ThrowsWhenTheRunIsCancelled()
        {
            var (known, symbol, node) = ContextDeclarations();
            var context = node("AppXmlContext");

            FluentActions.Invoking(() => ContextCollector.GetContextType(symbol(context), context, known, [], new System.Threading.CancellationToken(true)))
                .Should().ThrowExactly<System.OperationCanceledException>();
        }

        [TestMethod]
        public void ContextEmitter_Escape_EscapesQuotesAndBackslashes()
        {
            ContextEmitter.Escape("a\"b\\c").Should().Be("a\\\"b\\\\c");
        }

        [TestMethod]
        public void ContextEmitter_NamingPolicy_MapsEachKnownValue_AndNoneForAnyOther()
        {
            // The policy is read from the attribute as a number, so a value XmlKnownNamingPolicy does not name can be given.
            new[] { KnownNamingPolicy.Unspecified, KnownNamingPolicy.CamelCase, KnownNamingPolicy.SnakeCaseLower, KnownNamingPolicy.SnakeCaseUpper, KnownNamingPolicy.KebabCaseLower, KnownNamingPolicy.KebabCaseUpper, KnownNamingPolicy.PascalCase, (KnownNamingPolicy)7 }
                .Select(ContextEmitter.NamingPolicy)
                .Should().Equal(null, "XmlNamingPolicy.CamelCase", "XmlNamingPolicy.SnakeCaseLower", "XmlNamingPolicy.SnakeCaseUpper", "XmlNamingPolicy.KebabCaseLower", "XmlNamingPolicy.KebabCaseUpper", "XmlNamingPolicy.PascalCase", null);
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
        public void ConverterEmitter_CanLeafTag_IsTrueOnlyForAnAsciiNameInNoNamespace()
        {
            new[] { ("name", ""), ("name", "urn:x"), ("a:b", "") }.Select(tag => ConverterEmitter.CanLeafTag(tag.Item1, tag.Item2))
                .Should().Equal(true, false, false);
        }

        [TestMethod]
        public void ConverterEmitter_Escape_EscapesQuotesAndBackslashes()
        {
            ConverterEmitter.Escape("a\"b\\c").Should().Be("a\\\"b\\\\c");
        }

        [TestMethod]
        public void ConverterEmitter_IsLeafScalar_IsTrueForEveryKindButNone()
        {
            System.Enum.GetValues<ScalarKind>().Where(ConverterEmitter.IsLeafScalar)
                .Should().Equal(System.Enum.GetValues<ScalarKind>().Where(kind => kind is not ScalarKind.None));
        }

        [TestMethod]
        public void ConverterEmitter_Utf8Tag_WritesTheStartOrTheEndTagAsAUtf8Literal()
        {
            (ConverterEmitter.Utf8Tag("n", false), ConverterEmitter.Utf8Tag("n", true)).Should().Be(("\"<n>\"u8", "\"</n>\"u8"));
        }

        [TestMethod]
        public void ConverterEmitter_WriteScalar_OfANullableValueType_WritesItsValue()
        {
            // The nullable form of a value type is written from its value; the member was tested for null before.
            new[] { TypeRef.FromName("int", true), TypeRef.FromName("global::System.DateOnly", true) }
                .Select(type => (type.Kind, type.ClrTypeName, ConverterEmitter.WriteScalar("v", type)))
                .Should().Equal(
                    (ScalarKind.Int32, "int?", "writer.WriteNumberValue(v.Value)"),
                    (ScalarKind.DateOnly, "global::System.DateOnly?", "writer.WriteStringValue(v.Value)"));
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

            // The kind is the one TypeRef.FromName gives the name, which WriteScalar chooses the call by.
            scalars.Select(scalar => (scalar.Name, TypeRef.FromName(scalar.Name, false).Kind, ConverterEmitter.WriteScalar("v", TypeRef.FromName(scalar.Name, false))))
                .Should().Equal(scalars);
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
            // Through the interface that is not generic, as a caller that sees it only as IEnumerable enumerates it.
            var boxed = new List<object?>();
            foreach (var value in (System.Collections.IEnumerable)left)
            {
                boxed.Add(value);
            }

            boxed.Should().Equal(1, 2);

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
                ("NeverNilOwner", value with { NeverNilOwner = "global::App.Order" }),
                ("NullGetOwner", value with { NullGetOwner = "global::App.Order" }),
                ("ParameterIsRequired", value with { ParameterIsRequired = true }),
                ("Xsd, none", value with { Xsd = null }),
                ("Xsd, another detail", value with { Xsd = new XsdMemberDetails { Initializer = "new()" } }))
                .Should().BeEmpty();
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
        public void Naming_IsAsciiNcName_IsTrueOnlyForANameOfAsciiLettersWithNoColon()
        {
            new[] { "Name", "", ":name", "na:me", "näm", "na me" }.Select(Naming.IsAsciiNcName)
                .Should().Equal(true, false, false, false, false, false);
        }

        [TestMethod]
        public void Naming_IsXmlName_IsTrueOnlyForAnXmlName()
        {
            new[] { "Name", "", "1bad", "na me" }.Select(Naming.IsXmlName)
                .Should().Equal(true, false, false, false);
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
        public void SerializerGenerator_TransformContext_ThrowsWhenTheRunIsCancelled()
        {
            var (known, symbol, node) = ContextDeclarations();
            var context = node("AppXmlContext");

            FluentActions.Invoking(() => SerializerGenerator.TransformContext(symbol(context), context, known, new System.Threading.CancellationToken(true)))
                .Should().ThrowExactly<System.OperationCanceledException>();
        }

        [TestMethod]
        public void SerializerGenerator_TransformInvocation_RedirectsOnlyACallThatBindsToXmlSerializer()
        {
            // Each call is one the syntax predicate passes: an invocation of a member access named Serialize or
            // Deserialize. Only the one that binds to XmlSerializer is redirected.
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
                    public static void Run(Person person)
                    {
                        XmlSerializer.Serialize(person);
                        Nowhere.Serialize(person);
                        Other.Serialize(person);
                    }
                }
                """, new CSharpParseOptions(LanguageVersion.Preview));
            var compilation = CSharpCompilation.Create("Calls", [tree], GeneratorTestHost.MetadataReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var model = compilation.GetSemanticModel(tree);
            var calls = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().ToArray();

            var redirected = SerializerGenerator.TransformInvocation(calls[0], model, default)!.Value;
            (redirected.IsDeserialize, redirected.InputModifier, redirected.InputTypeName, redirected.ReturnTypeName).Should().Be((false, "", "global::Person", "string"));
            SerializerGenerator.TransformInvocation(calls[1], model, default).Should().BeNull("a call that binds to no method, as while it is being written");
            SerializerGenerator.TransformInvocation(calls[2], model, default).Should().BeNull("a method of another type");
            FluentActions.Invoking(() => SerializerGenerator.TransformInvocation(calls[0], model, new System.Threading.CancellationToken(true)))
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
        public void SymbolHelpers_GetAttributes_ListsEveryAttributeOfTheType_AndNoOther()
        {
            var compilation = Compile("using CloudNimble.Text.Xml.Serialization; [XmlRoot(ElementName = \"item\")] public class Named {}");
            var named = compilation.GetTypeByMetadataName("Named")!;

            SymbolHelpers.GetAttributes(named, KnownSymbols.Get(compilation).RootAttribute).Select(attribute => attribute.ToString())
                .Should().Equal("CloudNimble.Text.Xml.Serialization.XmlRootAttribute(ElementName = \"item\")");
            SymbolHelpers.GetAttributes(named, compilation.GetTypeByMetadataName("System.ObsoleteAttribute")).Should().BeEmpty();
        }

        [TestMethod]
        public void SymbolHelpers_GetConstructorString_ReadsAnArgumentGiven_AndNullForOneThatIsNot()
        {
            // XmlElement takes its name and its namespace in that order; an attribute given only a name has no second.
            var compilation = Compile("using CloudNimble.Text.Xml.Serialization; public class Holder { [XmlElement(\"item\")] public int Value { get; set; } }");
            var element = compilation.GetTypeByMetadataName("Holder")!.GetMembers("Value")[0].GetAttributes()[0];

            (SymbolHelpers.GetConstructorString(element, 0), SymbolHelpers.GetConstructorString(element, 1)).Should().Be(("item", (string?)null));
        }

        [TestMethod]
        public void SymbolHelpers_GetString_ReadsANamedArgumentGiven_AndNullForOneThatIsNot()
        {
            var compilation = Compile("using CloudNimble.Text.Xml.Serialization; [XmlRoot(ElementName = \"item\")] public class Named {}");
            var root = compilation.GetTypeByMetadataName("Named")!.GetAttributes()[0];

            (SymbolHelpers.GetString(root, "ElementName"), SymbolHelpers.GetString(root, "Namespace")).Should().Be(("item", (string?)null));
        }

        [TestMethod]
        public void SymbolHelpers_Inherits_IsTrueForABaseType_AndFalseForAnother()
        {
            var compilation = Compile("public class Parent {} public class Child : Parent {}");
            var child = compilation.GetTypeByMetadataName("Child")!;

            (SymbolHelpers.Inherits(child, compilation.GetTypeByMetadataName("Parent")), SymbolHelpers.Inherits(child, compilation.GetSpecialType(SpecialType.System_String)))
                .Should().Be((true, false));
        }

        [TestMethod]
        public void SymbolHelpers_IsScalar_RecognizesBuiltInTypes()
        {
            var compilation = Compile("public enum Kind { A } public class Holder { public int? Optional; }");
            var optional = ((IFieldSymbol)compilation.GetTypeByMetadataName("Holder")!.GetMembers("Optional")[0]).Type;

            new ITypeSymbol[]
            {
                compilation.GetSpecialType(SpecialType.System_Int32),
                compilation.GetSpecialType(SpecialType.System_String),
                compilation.GetSpecialType(SpecialType.System_Char),
                compilation.GetTypeByMetadataName("System.Guid")!,
                compilation.GetTypeByMetadataName("System.Uri")!,
                compilation.GetTypeByMetadataName("System.Version")!,
                compilation.GetTypeByMetadataName("System.TimeSpan")!,
                compilation.GetTypeByMetadataName("System.Half")!,
                compilation.GetTypeByMetadataName("Kind")!,
                optional,
                compilation.GetTypeByMetadataName("Holder")!,
            }.Select(type => (type.ToDisplayString(), SymbolHelpers.IsScalar(type))).Should().Equal(
                ("int", true), ("string", true), ("char", true), ("System.Guid", true), ("System.Uri", true), ("System.Version", true),
                ("System.TimeSpan", true), ("System.Half", true), ("Kind", true), ("int?", true), ("Holder", false));
        }

        [TestMethod]
        public void SymbolHelpers_UnwrapNullable_GivesTheValueTypeOfANullableOne_AndAnyOtherTypeAsItIs()
        {
            var compilation = Compile("public class Holder { public int? Optional; public string Name = \"\"; }");
            var holder = compilation.GetTypeByMetadataName("Holder")!;

            new[] { "Optional", "Name" }.Select(name => SymbolHelpers.UnwrapNullable(((IFieldSymbol)holder.GetMembers(name)[0]).Type).ToDisplayString())
                .Should().Equal("int", "string");
        }

        [TestMethod]
        public void ClosedTypeHierarchy_ConstructClosedDerived_GivesEachDerivedTypeTheTypeArgumentsItPassesToTheClosedType()
        {
            // A derived type passes its type parameters to the duo in any order or shape, or passes fixed types, which
            // must be the same types at run time: tuple element names and dynamic for object do not tell types apart.
            var (compilation, _, _) = GeneratorTestHost.RunOnNet11("""
                public closed class Duo<X, Y> { }
                public sealed class Same<A, B> : Duo<A, B> { }
                public sealed class Flip<A, B> : Duo<B, A> { }
                public sealed class Half<A> : Duo<A, int> { }
                public sealed class Twin<A> : Duo<A, A> { }
                public sealed class Grid<A> : Duo<A[], A> { }
                public sealed class Held<A> : Duo<Outer<A>.Inner, A> { }
                public sealed class Tupled<A> : Duo<A, (int, int)> { }
                public sealed class Loose<A> : Duo<A, object> { }
                public sealed class Rest : Duo<int, string> { }
                public class Outer<T> { public sealed class Inner : Duo<T, long> { } }
                """);
            var known = KnownSymbols.Get(compilation);
            var intType = compilation.GetSpecialType(SpecialType.System_Int32);
            var stringType = compilation.GetSpecialType(SpecialType.System_String);
            var duo = compilation.GetTypeByMetadataName("Duo`2")!;
            var inner = compilation.GetTypeByMetadataName("Outer`1")!.Construct(intType).GetTypeMembers("Inner")[0];
            var pair = compilation.CreateTupleTypeSymbol([intType, intType], ["Left", "Right"]);

            string Constructed(INamedTypeSymbol closed)
            {
                var derived = new List<string>();
                foreach (var listed in ClosedTypeHierarchy.DerivedTypes(closed)!)
                {
                    if (ClosedTypeHierarchy.ConstructClosedDerived(closed, listed, known, out var isGeneric) is { } constructed)
                    {
                        derived.Add(constructed.ToDisplayString() + (isGeneric ? "" : " (not generic)"));
                    }
                }

                return closed.ToDisplayString() + ": " + string.Join(", ", derived);
            }

            new[]
            {
                duo.Construct(stringType, stringType),
                duo.Construct(intType, stringType),
                duo.Construct(compilation.CreateArrayTypeSymbol(intType, 2), intType),
                duo.Construct(inner, intType),
                duo.Construct(stringType, pair),
                duo.Construct(stringType, compilation.DynamicType),
                duo.Construct(stringType, compilation.GetSpecialType(SpecialType.System_Int64)),
            }.Select(Constructed).Should().Equal(
                "Duo<string, string>: Same<string, string>, Flip<string, string>, Twin<string>",
                "Duo<int, string>: Same<int, string>, Flip<string, int>, Rest (not generic)",
                "Duo<int[*,*], int>: Same<int[*,*], int>, Flip<int, int[*,*]>, Half<int[*,*]>",
                "Duo<Outer<int>.Inner, int>: Same<Outer<int>.Inner, int>, Flip<int, Outer<int>.Inner>, Half<Outer<int>.Inner>, Held<int>",
                "Duo<string, (int Left, int Right)>: Same<string, (int Left, int Right)>, Flip<(int Left, int Right), string>, Tupled<string>",
                "Duo<string, dynamic>: Same<string, dynamic>, Flip<dynamic, string>, Loose<string>",
                "Duo<string, long>: Same<string, long>, Flip<long, string>, Outer<string>.Inner");
        }

        [TestMethod]
        public void ClosedTypeHierarchy_DerivedTypes_AreTheTypesIsClosedTypeAttributeLists_InTheSourceAndInAReferencedAssembly()
        {
            // The attribute lists each type whose base type is a construction of the closed type, nested or internal,
            // and one that passes its type parameter only inside another type, as Nest does. Deep derives through
            // Open, so it is listed for Open, which is not closed, and for nothing. The compilation is against the
            // .NET 11 base library on every host; only a .NET 11 host can load it and read the attribute.
            var (compilation, _, _) = GeneratorTestHost.RunOnNet11("""
                using System.Collections.Generic;
                public closed class Duo<X, Y> { }
                public sealed class Same<A, B> : Duo<A, B> { }
                public sealed class Nest<T> : Duo<List<T>, int> { }
                public sealed class Rest : Duo<int, string> { }
                public abstract class Open<T> : Duo<T, string> { }
                public sealed class Deep<T> : Open<T> { }
                public interface IMark { }
                public struct Spot { }
                public class Outer<T> { public sealed class Inner : Duo<T, long> { } }
                namespace Lib { internal sealed class Hid<T> : Duo<T, byte> { } }
                """);
            using var image = new System.IO.MemoryStream();
            compilation.Emit(image).Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();
            var referencing = CSharpCompilation.Create("Referencing", [], compilation.References.Append(MetadataReference.CreateFromImage(image.ToArray())));

            static string Name(INamedTypeSymbol type) => type.ContainingType is { } container
                ? Name(container) + "+" + type.MetadataName
                : (type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString() + ".") + type.MetadataName;

            static string[] Listed(Compilation from) => [.. ClosedTypeHierarchy.DerivedTypes(from.GetTypeByMetadataName("Duo`2")!)!.Select(Name).Order(System.StringComparer.Ordinal)];

            string[] expected = ["Lib.Hid`1", "Nest`1", "Open`1", "Outer`1+Inner", "Rest", "Same`2"];
            Listed(compilation).Should().Equal(expected);
            Listed(referencing).Should().Equal(expected);
#if NET11_0_OR_GREATER
            var loadContext = new System.Runtime.Loader.AssemblyLoadContext("ClosedDuo", isCollectible: true);
            try
            {
                image.Position = 0;
                var duo = loadContext.LoadFromStream(image).GetType("Duo`2")!;
                System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Runtime.CompilerServices.IsClosedTypeAttribute>(duo)!.DerivedTypes
                    .Select(type => type.FullName!).Order(System.StringComparer.Ordinal).Should().Equal(expected);
            }
            finally
            {
                loadContext.Unload();
            }
#endif
        }

        [TestMethod]
        public void ClosedTypeHierarchy_DerivedTypeThatLeavesATypeParameterOutOfItsBase_IsLeftOut_WhileTheCodeHasThatError()
        {
            // C# refuses Extra (CS9383), but a generator runs on code as it is typed, errors and all. C is matched with
            // nothing, so Extra has no type arguments for the duo and the context names only Same.
            var (compilation, diagnostics, generated) = GeneratorTestHost.RunOnNet11(GeneratedProgram.Usings + """
                public closed class Duo<X, Y> { }
                public sealed class Same<A, B> : Duo<A, B> { }
                public sealed class Extra<A, B, C> : Duo<A, B> { }

                public sealed class Drawing
                {
                    public Duo<int, string>? Pair { get; set; }
                }

                [XmlSerializable<Drawing>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }
                """);

            // CS8785 would say the generator failed.
            diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error || diagnostic.Id is "CS8785").Select(diagnostic => diagnostic.Id).Should().Equal("CS9383");
            compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(diagnostic => diagnostic.Id).Should().Equal("CS9383");
            generated.SelectMany(tree => tree.ToString().Split('\n'))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("XmlMetadataServices.RegisterClosedDerivedType<", System.StringComparison.Ordinal))
                .Should().Equal("XmlMetadataServices.RegisterClosedDerivedType<global::Duo<int, string>, global::Same<int, string>>();");
        }

        [TestMethod]
        public void ClosedTypeHierarchy_SolveClosedDerivedArguments_FollowsTheBaseTypesToTheClosedType()
        {
            // Deep reaches Base through Open, and passes its type parameter on through it. Other does not derive from Base.
            var compilation = Compile("""
                public class Base<A, B> { }
                public class Other<T> { }
                public abstract class Open<T> : Base<T, string> { }
                public sealed class Deep<T> : Open<T> { }
                """);
            var intType = compilation.GetSpecialType(SpecialType.System_Int32);
            var closed = compilation.GetTypeByMetadataName("Base`2")!.Construct(intType, compilation.GetSpecialType(SpecialType.System_String));

            new[] { "Other`1", "Deep`1" }
                .Select(name => ClosedTypeHierarchy.SolveClosedDerivedArguments(closed, compilation.GetTypeByMetadataName(name)!, compilation) is { } arguments
                    ? string.Join(", ", arguments.Select(argument => argument.ToDisplayString()))
                    : "none")
                .Should().Equal("none", "int");
        }

        [TestMethod]
        public void TypeGraphWalker_IsOpen_IsTrueForATypeParameter_AnUnboundGeneric_AndATypeBuiltFromOne()
        {
            var compilation = Compile("public class Box<T> { }");
            var box = compilation.GetTypeByMetadataName("Box`1")!;
            var list = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!;
            var intType = compilation.GetSpecialType(SpecialType.System_Int32);

            new ITypeSymbol[]
            {
                box,
                box.TypeParameters[0],
                compilation.CreateArrayTypeSymbol(box.TypeParameters[0]),
                list.ConstructUnboundGenericType(),
                list.Construct(box.TypeParameters[0]),
                intType,
                compilation.CreateArrayTypeSymbol(intType),
                list.Construct(intType),
            }.Select(type => (type.ToDisplayString(), TypeGraphWalker.IsOpen(type))).Should().Equal(
                ("Box<T>", true), ("T", true), ("T[]", true), ("System.Collections.Generic.List<>", true), ("System.Collections.Generic.List<T>", true),
                ("int", false), ("int[]", false), ("System.Collections.Generic.List<int>", false));
        }

        [TestMethod]
        public void TypeGraphWalker_IsOpen_OfAPointer_IsFalse()
        {
            // The language lets an array of pointers be a type argument, so [XmlSerializable<int*[]>] reaches IsOpen with
            // a pointer as the element of the array.
            var compilation = CSharpCompilation.Create(
                "Pointers",
                [CSharpSyntaxTree.ParseText("unsafe class Holder { public int* P; }")],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

            TypeGraphWalker.IsOpen(((IFieldSymbol)compilation.GetTypeByMetadataName("Holder")!.GetMembers("P")[0]).Type).Should().BeFalse();
        }

        [TestMethod]
        public void TypeGraphWalker_IsUnsupported_IsTrueForAPointer_AFunctionPointer_AndANativeInteger()
        {
            var compilation = CSharpCompilation.Create(
                "Pointers",
                [CSharpSyntaxTree.ParseText("unsafe class Holder { public int* P; public delegate*<void> F; public nint N; public nuint U; public int I; }", new CSharpParseOptions(LanguageVersion.Preview))],
                GeneratorTestHost.MetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
            var holder = compilation.GetTypeByMetadataName("Holder")!;

            new[] { "P", "F", "N", "U", "I" }.Select(name => TypeGraphWalker.IsUnsupported(((IFieldSymbol)holder.GetMembers(name)[0]).Type))
                .Should().Equal(true, true, true, true, false);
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
        public void XmlDiagnosticDescriptors_EachId_IsFourDigitsInAListedSubBand_AndHasItsBandsCategory()
        {
            // spec/29-diagnostic-ids.md, rules 1 and 8: XMLESS and four digits, never 0000 to 0099, inside a sub-band the
            // spec lists, and the category of the thousands band. A sub-band starts at a multiple of 100 and lies in one
            // band; the hundreds a band does not list are unassigned, so an id there fails.
            (int First, int Last, string Name)[] subBands =
            [
                (100, 199, "Context declaration"),
                (200, 299, "Listed types"),
                (300, 399, "Generation options"),
                (900, 999, "Compilation setup"),
                (1000, 1099, "Unsupported types"),
                (1100, 1199, "Constructors"),
                (1200, 1299, "Creation and population"),
                (1300, 1399, "Collections and dictionaries"),
                (2000, 2099, "Placement"),
                (2100, 2199, "Required, ignored and included members"),
                (2200, 2299, "Null and nil"),
                (2300, 2399, "Mixed content and CDATA"),
                (2400, 2499, "Extension data and unmapped members"),
                (2500, 2599, "Collections and choices"),
                (2600, 2699, "Value handling"),
                (3000, 3099, "XML names"),
                (3100, 3199, "The document element"),
                (3200, 3299, "Namespaces and prefixes"),
                (3300, 3399, "Enum member names"),
                (4000, 4099, "Derived type declarations"),
                (4100, 4199, "Discriminators"),
                (4200, 4299, "Closed types"),
                (4300, 4399, "Unions"),
                (5000, 5099, "Converters"),
                (5100, 5199, "Modifiers"),
                (5200, 5299, "Callbacks"),
                (6000, 6099, "Serializer calls"),
                (6100, 6199, "Options and contexts"),
                (6200, 6399, "The reader"),
                (6400, 6599, "The writer"),
                (6600, 6699, "The DOM"),
                (6700, 6799, "Encodings, HTTP and everything else"),
                (6800, 6999, "Security and limits"),
                (7000, 7499, "Obsolete members"),
                (7500, 7999, "Experimental members"),
                (8000, 8099, "Schema files"),
                (8100, 8199, "Invalid schemas"),
                (9000, 9099, "Generated names"),
                (9100, 9199, "Fidelity"),
                (9200, 9299, "Not acted on"),
                (9300, 9399, "Generation settings"),
            ];

            subBands.Where((subBand, index) =>
                    subBand.First % 100 != 0
                    || subBand.First / 1000 != subBand.Last / 1000
                    || subBand.Last < subBand.First
                    || (index > 0 && subBand.First <= subBands[index - 1].Last))
                .Select(subBand => subBand.Name)
                .Should().BeEmpty();

            string SubBand(string id) =>
                id.Length == 10 && int.TryParse(id[6..], out var number)
                    ? subBands.Where(subBand => number >= subBand.First && number <= subBand.Last)
                        .Select(subBand => subBand.Name)
                        .SingleOrDefault() ?? "no sub-band"
                    : "no sub-band";

            static string? BandCategory(string id) =>
                id.Length == 10
                && id.StartsWith("XMLESS", System.StringComparison.Ordinal)
                && id.Skip(6).All(char.IsAsciiDigit)
                && string.CompareOrdinal(id, "XMLESS0100") >= 0
                    ? id[6] switch
                    {
                        '0' => "XmlEssentials.Context",
                        '1' => "XmlEssentials.TypeShape",
                        '2' => "XmlEssentials.MemberMapping",
                        '3' => "XmlEssentials.Naming",
                        '4' => "XmlEssentials.Polymorphism",
                        '5' => "XmlEssentials.Converters",
                        '6' => "XmlEssentials.Usage",
                        '7' => "XmlEssentials.Lifecycle",
                        '8' => "XmlEssentials.XsdInput",
                        _ => "XmlEssentials.XsdOutput",
                    }
                    : null;

            var descriptors = typeof(XmlDiagnosticDescriptors)
                .GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(field => field.FieldType == typeof(DiagnosticDescriptor))
                .Select(field => (DiagnosticDescriptor)field.GetValue(null)!)
                .OrderBy(descriptor => descriptor.Id, System.StringComparer.Ordinal)
                .ToList();

            descriptors.Where(descriptor => BandCategory(descriptor.Id) != descriptor.Category)
                .Select(descriptor => $"{descriptor.Id} {descriptor.Category}")
                .Should().BeEmpty();
            descriptors.Select(descriptor => $"{descriptor.Id} {descriptor.Category}, {SubBand(descriptor.Id)}").Should().Equal(
                "XMLESS0100 XmlEssentials.Context, Context declaration",
                "XMLESS1000 XmlEssentials.TypeShape, Unsupported types",
                "XMLESS1100 XmlEssentials.TypeShape, Constructors",
                "XMLESS1101 XmlEssentials.TypeShape, Constructors",
                "XMLESS1102 XmlEssentials.TypeShape, Constructors",
                "XMLESS2000 XmlEssentials.MemberMapping, Placement",
                "XMLESS2001 XmlEssentials.MemberMapping, Placement",
                "XMLESS2002 XmlEssentials.MemberMapping, Placement",
                "XMLESS2003 XmlEssentials.MemberMapping, Placement",
                "XMLESS2100 XmlEssentials.MemberMapping, Required, ignored and included members",
                "XMLESS2200 XmlEssentials.MemberMapping, Null and nil",
                "XMLESS2201 XmlEssentials.MemberMapping, Null and nil",
                "XMLESS2202 XmlEssentials.MemberMapping, Null and nil",
                "XMLESS2203 XmlEssentials.MemberMapping, Null and nil",
                "XMLESS3000 XmlEssentials.Naming, XML names",
                "XMLESS3001 XmlEssentials.Naming, XML names",
                "XMLESS3100 XmlEssentials.Naming, The document element",
                "XMLESS3101 XmlEssentials.Naming, The document element",
                "XMLESS4000 XmlEssentials.Polymorphism, Derived type declarations",
                "XMLESS8000 XmlEssentials.XsdInput, Schema files",
                "XMLESS8100 XmlEssentials.XsdInput, Invalid schemas",
                "XMLESS8101 XmlEssentials.XsdInput, Invalid schemas",
                "XMLESS8102 XmlEssentials.XsdInput, Invalid schemas",
                "XMLESS9000 XmlEssentials.XsdOutput, Generated names",
                "XMLESS9100 XmlEssentials.XsdOutput, Fidelity",
                "XMLESS9200 XmlEssentials.XsdOutput, Not acted on");
        }

        [TestMethod]
        public void XmlDiagnosticDescriptors_EachMessage_EndsWithAPeriod_OffersNoChoice_AndIsLongerThanItsTitle()
        {
            // spec/29-diagnostic-ids.md, Messages: one fix, so never " or " and never "consider", and every message ends
            // with a period. The title names the mistake in a few words and does not repeat the message. A descriptor whose
            // format is {0} has its messages in XsdMessages, and each of those is held to the same rule.
            var descriptors = typeof(XmlDiagnosticDescriptors)
                .GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(field => field.FieldType == typeof(DiagnosticDescriptor))
                .Select(field => (DiagnosticDescriptor)field.GetValue(null)!)
                .ToList();
            var templates = typeof(XsdMessages)
                .GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(field => field.FieldType == typeof(XsdMessage))
                .Select(field => (Name: field.Name, Message: (XsdMessage)field.GetValue(null)!))
                .ToList();

            IEnumerable<string> FormatsOf(DiagnosticDescriptor descriptor)
            {
                var format = descriptor.MessageFormat.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return format == "{0}"
                    ? templates.Where(template => template.Message.Descriptor == descriptor).Select(template => template.Message.Template)
                    : [format];
            }

            descriptors.Where(descriptor => !FormatsOf(descriptor).Any()).Select(descriptor => descriptor.Id).Should().BeEmpty();
            templates.Where(template => template.Message.Descriptor.MessageFormat.ToString(System.Globalization.CultureInfo.InvariantCulture) != "{0}")
                .Select(template => template.Name)
                .Should().BeEmpty();
            descriptors.SelectMany(descriptor => FormatsOf(descriptor)
                    .Where(format => format.Contains(" or ", System.StringComparison.Ordinal)
                        || format.Contains("consider", System.StringComparison.OrdinalIgnoreCase)
                        || !format.EndsWith('.')
                        || descriptor.Title.ToString(System.Globalization.CultureInfo.InvariantCulture).Length >= format.Length)
                    .Select(format => descriptor.Id + ": " + format))
                .Should().BeEmpty();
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
        public void XsdParser_InvalidConstruct_OfAGlobalElementWithNoName_SaysToNameIt()
        {
            var element = new XElement(XName.Get("element", XsdParser.Xs));

            XsdParser.InvalidConstruct(element, new XElement(XName.Get("schema", XsdParser.Xs)), "Row", "row.xsd")
                .Should().Be(((XObject)element, "A global xs:element in 'row.xsd' has no name. Add a name attribute."));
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

        /// <summary>
        /// Compiles <paramref name="source"/> as a library against the platform and the runtime library.
        /// </summary>
        /// <param name="source">The C# source.</param>
        /// <returns>The compilation.</returns>
        private static CSharpCompilation Compile(string source)
        {
            return CSharpCompilation.Create("Symbols", [CSharpSyntaxTree.ParseText(source)], GeneratorTestHost.MetadataReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        /// <summary>
        /// Compiles a partial context, a context that is not partial, and a record, as the attribute provider hands
        /// them over.
        /// </summary>
        /// <returns>
        /// The known types of the compilation, the declared symbol of a node, and the declaration of a type with a name.
        /// </returns>
        private static (KnownSymbols Known, System.Func<Microsoft.CodeAnalysis.SyntaxNode, ISymbol> Symbol, System.Func<string, Microsoft.CodeAnalysis.SyntaxNode> Node) ContextDeclarations()
        {
            var tree = CSharpSyntaxTree.ParseText("""
                using CloudNimble.Text.Xml.Serialization;

                public sealed class Person
                {
                }

                internal partial class AppXmlContext : XmlSerializerContext
                {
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
            return (
                KnownSymbols.Get(compilation),
                node => model.GetDeclaredSymbol(node)!,
                name => root.DescendantNodes().First(node => node is TypeDeclarationSyntax type && type.Identifier.ValueText == name));
        }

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

        private static MemberSpec SampleMember(string name)
        {
            return new MemberSpec(name, TypeRef.FromName("string", false), name, "", false, false, false, false, false, "", TypeRef.None, false, false, true, MemberIgnoreCondition.Never, null, false, false);
        }

        #endregion

    }

}
