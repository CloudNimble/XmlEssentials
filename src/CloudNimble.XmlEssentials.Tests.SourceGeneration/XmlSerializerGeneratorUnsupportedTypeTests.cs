using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// A type that no generated code can name, a pointer, a function pointer or a ref struct, is reported as XMLESS1000
    /// wherever it is met, alone or inside an array or a type argument, and nothing that is generated mentions it: the
    /// rest of the context is generated and compiles.
    /// </summary>
    [TestClass]
    public class XmlSerializerGeneratorUnsupportedTypeTests
    {

        #region Fields

        private const string Context = "\n[XmlSerializable<Other>]\ninternal partial class AppXmlContext : XmlSerializerContext { }\n"
            + "public sealed class Other { public int Id { get; set; } }\n";

        private const string Usings = "using System;\nusing System.Collections.Generic;\nusing CloudNimble.Text.Xml.Serialization;\n";

        #endregion

        #region Public Methods

        [TestMethod]
        [DataRow("int*[]", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,1)-(4,24) XmlSerializable<int*[]>", DisplayName = "an array of pointers")]
        [DataRow("int*[][]", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,1)-(4,26) XmlSerializable<int*[][]>", DisplayName = "an array of arrays of pointers")]
        [DataRow("delegate*<int, void>[]", "Error XMLESS1000: 'delegate*<int, void>' cannot be serialized. Replace it with a supported type. @ (4,1)-(4,40) XmlSerializable<delegate*<int, void>[]>", DisplayName = "an array of function pointers")]
        [DataRow("List<int*[]>", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,1)-(4,30) XmlSerializable<List<int*[]>>", DisplayName = "a list of arrays of pointers")]
        [DataRow("Outer<int*[]>.Inner", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,1)-(4,37) XmlSerializable<Outer<int*[]>.Inner>", DisplayName = "a type nested in a generic type over an array of pointers")]
        public void ListedTypeThatHoldsATypeNoCodeCanName_IsReported_AndTheRestIsGenerated(string listed, string expected)
        {
            var source = Usings + "public sealed class Outer<T> { public sealed class Inner { public int Id { get; set; } } }\n"
                + "[XmlSerializable<" + listed + ">]" + Context;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source);

            GeneratorTestHost.DescribeSourceDiagnostics(diagnostics).Should().Equal(expected);
            Errors(compilation).Should().BeEmpty();
            ContextProperties(compilation).Should().Equal("Default", "Other");
        }

        [TestMethod]
        [DataRow("public int* Pointer { get; set; }", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,82)-(4,89) Pointer", DisplayName = "a pointer")]
        [DataRow("public delegate*<int, void> Call { get; set; }", "Error XMLESS1000: 'delegate*<int, void>' cannot be serialized. Replace it with a supported type. @ (4,98)-(4,102) Call", DisplayName = "a function pointer")]
        [DataRow("public int*[] Values { get; set; }", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,84)-(4,90) Values", DisplayName = "an array of pointers")]
        [DataRow("public int*[][] Nested { get; set; }", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,86)-(4,92) Nested", DisplayName = "an array of arrays of pointers")]
        [DataRow("public delegate*<int, void>[] Calls { get; set; }", "Error XMLESS1000: 'delegate*<int, void>' cannot be serialized. Replace it with a supported type. @ (4,100)-(4,105) Calls", DisplayName = "an array of function pointers")]
        [DataRow("public List<int*[]> Listed { get; set; }", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,90)-(4,96) Listed", DisplayName = "a list of arrays of pointers")]
        [DataRow("public Dictionary<string, int*[]> Named { get; set; }", "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (4,104)-(4,109) Named", DisplayName = "a dictionary of arrays of pointers")]
        [DataRow("public Span<int> Window => default;", "Error XMLESS1000: 'System.Span<int>' cannot be serialized. Replace it with a supported type. @ (4,87)-(4,93) Window", DisplayName = "a span")]
        [DataRow("public ReadOnlySpan<char> Chars => default;", "Error XMLESS1000: 'System.ReadOnlySpan<char>' cannot be serialized. Replace it with a supported type. @ (4,96)-(4,101) Chars", DisplayName = "a read-only span")]
        [DataRow("public Cursor Position => default;", "Error XMLESS1000: 'Cursor' cannot be serialized. Replace it with a supported type. @ (4,84)-(4,92) Position", DisplayName = "a ref struct of the program")]
        public void MemberOfATypeNoCodeCanName_IsReported_AndTheRestOfTheTypeIsGenerated(string member, string expected)
        {
            var source = Usings
                + "public ref struct Cursor { public int At; }\n"
                + "public sealed unsafe class Holder { public string? Name { get; set; } " + member + " }\n"
                + "[XmlSerializable<Holder>]" + Context;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source);

            GeneratorTestHost.DescribeSourceDiagnostics(diagnostics).Should().Equal(expected);
            Errors(compilation).Should().BeEmpty();
            ContextProperties(compilation).Should().Equal("Default", "Holder", "Other");
        }

        [TestMethod]
        public void DynamicMember_IsNoTypeNoCodeCanName()
        {
            // dynamic is object to the runtime, and a type argument like any other.
            var source = Usings
                + "public sealed class Holder { public dynamic? Value { get; set; } public System.Collections.Generic.List<dynamic> Values { get; set; } = new(); }\n"
                + "[XmlSerializable<Holder>]" + Context;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source);

            GeneratorTestHost.DescribeSourceDiagnostics(diagnostics).Should().BeEmpty();
            Errors(compilation).Should().BeEmpty();
            ContextProperties(compilation).Should().Equal("Default", "Holder", "Other");
        }

        [TestMethod]
        public void DynamicMember_IsWrittenAndReadAsAnObjectMemberIs()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + """
                public sealed class Holder
                {
                    public dynamic? Value { get; set; }
                }

                [XmlSerializable<Holder>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
                [XmlSerializable<Holder>]
                internal partial class FastXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    public static string Run()
                    {
                        return Both.Write(new Holder { Value = "text" }, new AppXmlContext(Plain()).Holder, new FastXmlContext(Plain()).Holder, Plain(),
                            h => ((object?)h.Value)?.GetType().Name ?? "null");
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                // An object member is read back as the element it was written as, by the context and by reflection.
                "<Holder><Value>text</Value></Holder>", "fast path: same", "reflection: same", "XmlElement", "XmlElement"));
        }

        [TestMethod]
        public void TypeNoCodeCanName_HeldByTwoMembers_IsReportedOnce()
        {
            var source = Usings
                + "public sealed unsafe class Holder { public int*[] First { get; set; } public List<int*[]> Second { get; set; } }\n"
                + "[XmlSerializable<Holder>]" + Context;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source);

            GeneratorTestHost.DescribeSourceDiagnostics(diagnostics).Should().Equal(
                "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (3,50)-(3,55) First");
            Errors(compilation).Should().BeEmpty();
            ContextProperties(compilation).Should().Equal("Default", "Holder", "Other");
        }

        [TestMethod]
        public void FieldOfATypeNoCodeCanName_IsReported_WhenFieldsAreIncluded()
        {
            var source = Usings
                + "public sealed unsafe class Holder { public int Id; public int*[] Values; }\n"
                + "[XmlSourceGenerationOptions(IncludeFields = true)]\n[XmlSerializable<Holder>]" + Context;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source);

            GeneratorTestHost.DescribeSourceDiagnostics(diagnostics).Should().Equal(
                "Error XMLESS1000: 'int*' cannot be serialized. Replace it with a supported type. @ (3,65)-(3,71) Values");
            Errors(compilation).Should().BeEmpty();
            ContextProperties(compilation).Should().Equal("Default", "Holder", "Other");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the instance properties the context declares, the generated ones included, in name order.
        /// </summary>
        /// <param name="compilation">The compilation with the generated code.</param>
        /// <returns>The names.</returns>
        private static string[] ContextProperties(Compilation compilation)
        {
            return [.. compilation.GetTypeByMetadataName("AppXmlContext")!.GetMembers().OfType<IPropertySymbol>()
                .Where(property => property.DeclaredAccessibility is Accessibility.Public)
                .Select(property => property.Name).OrderBy(name => name, System.StringComparer.Ordinal)];
        }

        /// <summary>
        /// Returns every error of the compilation, the generated code included.
        /// </summary>
        /// <param name="compilation">The compilation with the generated code.</param>
        /// <returns>The errors, described.</returns>
        private static string[] Errors(Compilation compilation)
        {
            return [.. compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => GeneratorTestHost.Describe(d))];
        }

        #endregion

    }

}
