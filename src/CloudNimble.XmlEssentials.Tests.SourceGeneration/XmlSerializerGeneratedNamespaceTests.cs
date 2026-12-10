using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// A member that <c>[XmlElement]</c> or <c>[XmlArray]</c> puts in no namespace, inside a document element that
    /// has one, is written and read by a generated context as the reflection resolver writes and reads it. Each test
    /// compiles a program with the generator and runs it.
    /// </summary>
    [TestClass]
    public class XmlSerializerGeneratedNamespaceTests
    {

        #region Fields

        /// <summary>
        /// Types in the namespace <c>urn:p</c>. In <c>Inside</c> every member is in that namespace; in each of the
        /// others, one member is in no namespace and nothing else keeps the type from a write fast path.
        /// </summary>
        private const string Types = """
            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class Inside
            {
                [XmlAttribute]
                public string? Code { get; set; }

                public string? Title { get; set; }

                public int Count { get; set; }

                [XmlArray("tags")]
                public List<string>? Tags { get; set; }

                [XmlElement("mark")]
                public List<int>? Marks { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class ElementOut
            {
                public string? Title { get; set; }

                [XmlElement("local", Namespace = "")]
                public string? Local { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class ConstructedOut
            {
                public string? Title { get; set; }

                [XmlElement("count", "")]
                public int Count { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class TypedOut
            {
                public string? Title { get; set; }

                [XmlElement<string>("local", "")]
                public string? Local { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class WrapperOut
            {
                public string? Title { get; set; }

                [XmlArray("tags", Namespace = "")]
                public List<string>? Tags { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class ItemsOut
            {
                public string? Title { get; set; }

                [XmlElement("tag", Namespace = "")]
                public List<string>? Tags { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class ItemsElsewhere
            {
                public string? Title { get; set; }

                [XmlArray("tags")]
                [XmlArrayItem("tag", Namespace = "urn:t")]
                public List<string>? Tags { get; set; }
            }

            [XmlRoot("page", Namespace = "urn:p")]
            public sealed class ItemsInNoNamespace
            {
                public string? Title { get; set; }

                [XmlArray("tags")]
                [XmlArrayItem("tag", Namespace = "")]
                public List<string>? Tags { get; set; }
            }

            [XmlSerializable<Inside>]
            [XmlSerializable<ElementOut>]
            [XmlSerializable<ConstructedOut>]
            [XmlSerializable<TypedOut>]
            [XmlSerializable<WrapperOut>]
            [XmlSerializable<ItemsOut>]
            [XmlSerializable<ItemsElsewhere>]
            [XmlSerializable<ItemsInNoNamespace>]
            internal partial class AppXmlContext : XmlSerializerContext
            {
            }

            [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
            [XmlSerializable<Inside>]
            [XmlSerializable<ElementOut>]
            [XmlSerializable<ConstructedOut>]
            [XmlSerializable<TypedOut>]
            [XmlSerializable<WrapperOut>]
            [XmlSerializable<ItemsOut>]
            [XmlSerializable<ItemsElsewhere>]
            [XmlSerializable<ItemsInNoNamespace>]
            internal partial class FastXmlContext : XmlSerializerContext
            {
            }

            public static class Show
            {
                public static string List<T>(List<T>? items) => items is null ? "null" : "[" + string.Join(",", items) + "]";

                public static string Text(string? value) => value ?? "null";
            }

            public static class Options
            {
                public static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };
            }

            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void ElementInNoNamespace_IsWrittenWithAnEmptyDefaultNamespace_AndNotByTheFastPath()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    public static string Run()
                    {
                        return string.Join("\n",
                            Both.Write(new ElementOut { Title = "t", Local = "l" }, new AppXmlContext(Options.Plain()).ElementOut, new FastXmlContext(Options.Plain()).ElementOut, Options.Plain(),
                                e => Show.Text(e.Title) + "," + Show.Text(e.Local)),
                            Both.Write(new ElementOut { Title = "t" }, new AppXmlContext(Options.Plain()).ElementOut, new FastXmlContext(Options.Plain()).ElementOut, Options.Plain(),
                                e => Show.Text(e.Title) + "," + Show.Text(e.Local)),
                            Both.Write(new ConstructedOut { Title = "t", Count = 3 }, new AppXmlContext(Options.Plain()).ConstructedOut, new FastXmlContext(Options.Plain()).ConstructedOut, Options.Plain(),
                                c => Show.Text(c.Title) + "," + c.Count),
                            Both.Write(new TypedOut { Title = "t", Local = "l" }, new AppXmlContext(Options.Plain()).TypedOut, new FastXmlContext(Options.Plain()).TypedOut, Options.Plain(),
                                e => Show.Text(e.Title) + "," + Show.Text(e.Local)));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                "<page xmlns=\"urn:p\"><Title>t</Title><local xmlns=\"\">l</local></page>", NoFastPath("ElementOut"), "reflection: same", "t,l", "t,l",
                "<page xmlns=\"urn:p\"><Title>t</Title><local xmlns=\"\"" + GeneratedProgram.Nil + "/></page>", NoFastPath("ElementOut"), "reflection: same", "t,null", "t,null",
                "<page xmlns=\"urn:p\"><Title>t</Title><count xmlns=\"\">3</count></page>", NoFastPath("ConstructedOut"), "reflection: same", "t,3", "t,3",
                "<page xmlns=\"urn:p\"><Title>t</Title><local xmlns=\"\">l</local></page>", NoFastPath("TypedOut"), "reflection: same", "t,l", "t,l"));
        }

        [TestMethod]
        public void EveryMemberInTheRootNamespace_IsWrittenByTheFastPath()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    public static string Run()
                    {
                        var value = new Inside { Code = "c", Title = "t", Count = 2, Tags = ["a", "b"], Marks = [1, 2] };
                        return Both.Write(value, new AppXmlContext(Options.Plain()).Inside, new FastXmlContext(Options.Plain()).Inside, Options.Plain(),
                            i => Show.Text(i.Code) + "," + Show.Text(i.Title) + "," + i.Count + "," + Show.List(i.Tags) + "," + Show.List(i.Marks));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(
                "<page xmlns=\"urn:p\" Code=\"c\"><Title>t</Title><Count>2</Count><tags><string>a</string><string>b</string></tags><mark>1</mark><mark>2</mark></page>\n" +
                "fast path: same\nreflection: same\nc,t,2,[a,b],[1,2]\nc,t,2,[a,b],[1,2]");
        }

        [TestMethod]
        public void ItemsWithANamespaceOfTheirOwn_AreWrittenInIt_AndNotByTheFastPath()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    public static string Run()
                    {
                        return string.Join("\n",
                            Both.Write(new ItemsElsewhere { Title = "t", Tags = ["a", "b"] }, new AppXmlContext(Options.Plain()).ItemsElsewhere, new FastXmlContext(Options.Plain()).ItemsElsewhere, Options.Plain(),
                                i => Show.Text(i.Title) + "," + Show.List(i.Tags)),
                            Both.Write(new ItemsInNoNamespace { Title = "t", Tags = ["a", "b"] }, new AppXmlContext(Options.Plain()).ItemsInNoNamespace, new FastXmlContext(Options.Plain()).ItemsInNoNamespace, Options.Plain(),
                                i => Show.Text(i.Title) + "," + Show.List(i.Tags)));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                "<page xmlns=\"urn:p\"><Title>t</Title><tags><tag xmlns=\"urn:t\">a</tag><tag xmlns=\"urn:t\">b</tag></tags></page>", NoFastPath("ItemsElsewhere"), "reflection: same", "t,[a,b]", "t,[a,b]",
                "<page xmlns=\"urn:p\"><Title>t</Title><tags><tag xmlns=\"\">a</tag><tag xmlns=\"\">b</tag></tags></page>", NoFastPath("ItemsInNoNamespace"), "reflection: same", "t,[a,b]", "t,[a,b]"));
        }

        [TestMethod]
        public void MemberInNoNamespace_IsReadOnlyFromAnElementInNoNamespace()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    public static string Run()
                    {
                        var element = new AppXmlContext(Options.Plain()).ElementOut;
                        var wrapper = new AppXmlContext(Options.Plain()).WrapperOut;
                        var items = new AppXmlContext(Options.Plain()).ItemsOut;
                        static string Element(ElementOut e) => Show.Text(e.Title) + "," + Show.Text(e.Local);
                        static string Wrapper(WrapperOut w) => Show.Text(w.Title) + "," + Show.List(w.Tags);
                        static string Items(ItemsOut i) => Show.Text(i.Title) + "," + Show.List(i.Tags);
                        return string.Join("\n",
                            Both.Read("<page xmlns=\"urn:p\"><Title>t</Title><local xmlns=\"\">l</local></page>", element, Options.Plain(), Element),
                            Both.Read("<page xmlns=\"urn:p\"><Title>t</Title><local>l</local></page>", element, Options.Plain(), Element),
                            Both.Read("<page xmlns=\"urn:p\"><Title>t</Title><x:local xmlns:x=\"urn:x\">l</x:local></page>", element, Options.Plain(), Element),
                            Both.Read("<p:page xmlns:p=\"urn:p\"><p:Title>t</p:Title><local>l</local></p:page>", element, Options.Plain(), Element),
                            Both.Read("<page xmlns=\"urn:p\"><tags xmlns=\"\"><string>a</string></tags></page>", wrapper, Options.Plain(), Wrapper),
                            Both.Read("<page xmlns=\"urn:p\"><tags><string>a</string></tags></page>", wrapper, Options.Plain(), Wrapper),
                            Both.Read("<page xmlns=\"urn:p\"><tags xmlns=\"\"><string xmlns=\"urn:p\">a</string></tags></page>", wrapper, Options.Plain(), Wrapper),
                            Both.Read("<page xmlns=\"urn:p\"><tag xmlns=\"\">a</tag><tag>b</tag><tag xmlns=\"\">c</tag></page>", items, Options.Plain(), Items));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                // Only the element in no namespace is the member; one in the root's namespace or in another is not.
                "t,l", "t,null", "t,null", "t,l",
                // Only the wrapper in no namespace is the member. Every element in that wrapper is an item, whatever its
                // namespace, as the reader has it for any wrapper.
                "null,[a]", "null,null", "null,[a]",
                // With no wrapper each item is the member's element, so only the items in no namespace are read.
                "null,[a,c]"));
        }

        [TestMethod]
        public void WrappedCollectionInNoNamespace_IsWrittenWithAnEmptyDefaultNamespace_AndNotByTheFastPath()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + Types + """
                public static class Use
                {
                    public static string Run()
                    {
                        return string.Join("\n",
                            Both.Write(new WrapperOut { Title = "t", Tags = ["a", "b"] }, new AppXmlContext(Options.Plain()).WrapperOut, new FastXmlContext(Options.Plain()).WrapperOut, Options.Plain(),
                                w => Show.Text(w.Title) + "," + Show.List(w.Tags)),
                            Both.Write(new WrapperOut { Title = "t" }, new AppXmlContext(Options.Plain()).WrapperOut, new FastXmlContext(Options.Plain()).WrapperOut, Options.Plain(),
                                w => Show.Text(w.Title) + "," + Show.List(w.Tags)),
                            Both.Write(new ItemsOut { Title = "t", Tags = ["a", "b"] }, new AppXmlContext(Options.Plain()).ItemsOut, new FastXmlContext(Options.Plain()).ItemsOut, Options.Plain(),
                                i => Show.Text(i.Title) + "," + Show.List(i.Tags)));
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                "<page xmlns=\"urn:p\"><Title>t</Title><tags xmlns=\"\"><string>a</string><string>b</string></tags></page>", NoFastPath("WrapperOut"), "reflection: same", "t,[a,b]", "t,[a,b]",
                "<page xmlns=\"urn:p\"><Title>t</Title><tags xmlns=\"\"" + GeneratedProgram.Nil + "/></page>", NoFastPath("WrapperOut"), "reflection: same", "t,null", "t,null",
                "<page xmlns=\"urn:p\"><Title>t</Title><tag xmlns=\"\">a</tag><tag xmlns=\"\">b</tag></page>", NoFastPath("ItemsOut"), "reflection: same", "t,[a,b]", "t,[a,b]"));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the line <c>Both.Write</c> gives when the serialization-only context has no write fast path for a type.
        /// </summary>
        /// <param name="type">The name of the type.</param>
        /// <returns>The line.</returns>
        private static string NoFastPath(string type)
        {
            return "fast path: InvalidOperationException: The type info for '" + type + "' was generated in XmlSourceGenerationMode.Serialization, which provides no property metadata. "
                + "It can only write a type that has a write fast path, with the options it was compiled for. Use XmlSourceGenerationMode.Default or XmlSourceGenerationMode.Metadata.";
        }

        #endregion

    }

}
