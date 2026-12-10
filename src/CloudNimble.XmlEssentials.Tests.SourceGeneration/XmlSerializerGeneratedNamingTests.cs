using System.Collections.Generic;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Each naming policy that <c>[XmlSourceGenerationOptions]</c> names is applied by the write fast path, whose names
    /// are worked out at compile time, and is seeded into the options of the context's <c>Default</c>, which the
    /// runtime library reads with. Each test compiles a program with the generator and runs it.
    /// </summary>
    /// <remarks>
    /// The names expected here are the names <c>System.Text.Json.JsonNamingPolicy</c> of the same name gives on .NET 11:
    /// camel case lowercases the leading run of uppercase letters but the last of a run that a lowercase letter follows;
    /// the other policies start a word at an uppercase letter after a lowercase letter or a digit, and at the last of a
    /// run of uppercase letters that a lowercase letter follows, so a digit stays with the word before it
    /// (<c>Line2Address</c> is <c>line2_address</c>), and Pascal case capitalizes each word and lowercases the rest
    /// (<c>userID2</c> is <c>UserId2</c>). A name that <c>[XmlRoot]</c> gives a type is used as it is.
    /// </remarks>
    [TestClass]
    public class XmlSerializerGeneratedNamingTests
    {

        #region Fields

        /// <summary>
        /// A program whose members are named to stress a policy: an acronym, an acronym followed by a word, a lowercase
        /// first letter with an acronym and a digit, a digit before a word, and single letters of each case.
        /// </summary>
        /// <remarks>
        /// <c>SETTINGS</c> is replaced with the arguments of <c>[XmlSourceGenerationOptions]</c> and <c>RUNTIME</c>
        /// with the same policies set on the options the reflection resolver is given.
        /// </remarks>
        private const string Program = """
            public sealed class Widget
            {
                public int SizeMM { get; set; }
            }

            [XmlRoot("rssFeed")]
            public sealed class Channel
            {
            }

            public sealed class Probe
            {
                [XmlAttribute]
                public string? AttributeID { get; set; }

                public string? ID { get; set; }

                public string? XMLHttpRequest { get; set; }

                public string? userID2 { get; set; }

                public int Line2Address { get; set; }

                public int X { get; set; }

                public int z { get; set; }

                [XmlArray]
                public List<Widget>? WidgetList { get; set; }

                public Dictionary<string, int>? KeyMap { get; set; }

                [XmlArray]
                public List<Channel>? Channels { get; set; }
            }

            [XmlSourceGenerationOptions(OmitXmlDeclaration = true, SETTINGS)]
            [XmlSerializable<Probe>]
            internal partial class SeededXmlContext : XmlSerializerContext
            {
            }

            [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization, OmitXmlDeclaration = true, SETTINGS)]
            [XmlSerializable<Probe>]
            internal partial class FastXmlContext : XmlSerializerContext
            {
            }

            public static class Use
            {
                private static string Name(XmlNamingPolicy? policy)
                {
                    return policy is null ? "null"
                        : ReferenceEquals(policy, XmlNamingPolicy.CamelCase) ? "CamelCase"
                        : ReferenceEquals(policy, XmlNamingPolicy.SnakeCaseLower) ? "SnakeCaseLower"
                        : ReferenceEquals(policy, XmlNamingPolicy.SnakeCaseUpper) ? "SnakeCaseUpper"
                        : ReferenceEquals(policy, XmlNamingPolicy.KebabCaseLower) ? "KebabCaseLower"
                        : ReferenceEquals(policy, XmlNamingPolicy.KebabCaseUpper) ? "KebabCaseUpper"
                        : ReferenceEquals(policy, XmlNamingPolicy.PascalCase) ? "PascalCase"
                        : policy.GetType().Name;
                }

                public static string Run()
                {
                    var seeded = SeededXmlContext.Default.Options;
                    var value = new Probe
                    {
                        AttributeID = "a",
                        ID = "i",
                        XMLHttpRequest = "x",
                        userID2 = "u",
                        Line2Address = 2,
                        X = 3,
                        z = 4,
                        WidgetList = [new Widget { SizeMM = 5 }],
                        KeyMap = new Dictionary<string, int> { ["FirstKey"] = 6 },
                        Channels = [new Channel()],
                    };
                    return "seed: " + Name(seeded.PropertyNamingPolicy) + "," + Name(seeded.ElementNamingPolicy) + "," + Name(seeded.AttributeNamingPolicy) + "\n"
                        + Both.Write(value, SeededXmlContext.Default.Probe, FastXmlContext.Default.Probe, new XmlSerializerOptions { OmitXmlDeclaration = true, RUNTIME },
                            p => p.AttributeID + "," + p.ID + "," + p.XMLHttpRequest + "," + p.userID2 + "," + p.Line2Address + "," + p.X + "," + p.z
                                + "," + string.Join("+", p.WidgetList!.Select(w => w.SizeMM)) + "," + string.Join("+", p.KeyMap!.Select(k => k.Key + "=" + k.Value)) + "," + p.Channels!.Count);
                }
            }

            """;

        #endregion

        #region Public Methods

        [TestMethod]
        [DataRow("KebabCaseLower", "CamelCase", "SnakeCaseUpper", "probe,ATTRIBUTE_ID,id,xmlHttpRequest,userID2,line2Address,x,z,widgetList,widget,sizeMM,keyMap,first-key,channels")]
        [DataRow("PascalCase", "SnakeCaseLower", "KebabCaseUpper", "probe,ATTRIBUTE-ID,id,xml_http_request,user_id2,line2_address,x,z,widget_list,widget,size_mm,key_map,FirstKey,channels")]
        [DataRow("CamelCase", "SnakeCaseUpper", "PascalCase", "PROBE,AttributeId,ID,XML_HTTP_REQUEST,USER_ID2,LINE2_ADDRESS,X,Z,WIDGET_LIST,WIDGET,SIZE_MM,KEY_MAP,firstKey,CHANNELS")]
        [DataRow("SnakeCaseUpper", "KebabCaseLower", "CamelCase", "probe,attributeID,id,xml-http-request,user-id2,line2-address,x,z,widget-list,widget,size-mm,key-map,FIRST_KEY,channels")]
        [DataRow("CamelCase", "KebabCaseUpper", "SnakeCaseLower", "PROBE,attribute_id,ID,XML-HTTP-REQUEST,USER-ID2,LINE2-ADDRESS,X,Z,WIDGET-LIST,WIDGET,SIZE-MM,KEY-MAP,firstKey,CHANNELS")]
        [DataRow("SnakeCaseLower", "PascalCase", "KebabCaseLower", "Probe,attribute-id,Id,XmlHttpRequest,UserId2,Line2Address,X,Z,WidgetList,Widget,SizeMm,KeyMap,first_key,Channels")]
        [DataRow(null, "SnakeCaseUpper", null, "PROBE,AttributeID,ID,XML_HTTP_REQUEST,USER_ID2,LINE2_ADDRESS,X,Z,WIDGET_LIST,WIDGET,SIZE_MM,KEY_MAP,FirstKey,CHANNELS")]
        [DataRow(null, null, "KebabCaseUpper", "Probe,ATTRIBUTE-ID,ID,XMLHttpRequest,userID2,Line2Address,X,z,WidgetList,Widget,SizeMM,KeyMap,FirstKey,Channels")]
        public void ElementAndAttributeNamingPolicies_TakePrecedenceOverThePropertyPolicy_InTheFastPathAndInTheSeed(string? property, string? element, string? attribute, string names)
        {
            Run(property, element, attribute).Should().Be(Expected(property, element, attribute, names));
        }

        [TestMethod]
        [DataRow("CamelCase", "probe,attributeID,id,xmlHttpRequest,userID2,line2Address,x,z,widgetList,widget,sizeMM,keyMap,firstKey,channels")]
        [DataRow("SnakeCaseLower", "probe,attribute_id,id,xml_http_request,user_id2,line2_address,x,z,widget_list,widget,size_mm,key_map,first_key,channels")]
        [DataRow("SnakeCaseUpper", "PROBE,ATTRIBUTE_ID,ID,XML_HTTP_REQUEST,USER_ID2,LINE2_ADDRESS,X,Z,WIDGET_LIST,WIDGET,SIZE_MM,KEY_MAP,FIRST_KEY,CHANNELS")]
        [DataRow("KebabCaseLower", "probe,attribute-id,id,xml-http-request,user-id2,line2-address,x,z,widget-list,widget,size-mm,key-map,first-key,channels")]
        [DataRow("KebabCaseUpper", "PROBE,ATTRIBUTE-ID,ID,XML-HTTP-REQUEST,USER-ID2,LINE2-ADDRESS,X,Z,WIDGET-LIST,WIDGET,SIZE-MM,KEY-MAP,FIRST-KEY,CHANNELS")]
        [DataRow("PascalCase", "Probe,AttributeId,Id,XmlHttpRequest,UserId2,Line2Address,X,Z,WidgetList,Widget,SizeMm,KeyMap,FirstKey,Channels")]
        public void PropertyNamingPolicy_NamesEveryElementAttributeAndKey_InTheFastPathAndInTheSeed(string policy, string names)
        {
            Run(policy, null, null).Should().Be(Expected(policy, null, null, names));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns what the program gives when every name comes out as <paramref name="names"/> lists it.
        /// </summary>
        /// <param name="property">The property naming policy, or null for none.</param>
        /// <param name="element">The element naming policy, or null for none.</param>
        /// <param name="attribute">The attribute naming policy, or null for none.</param>
        /// <param name="names">
        /// The names, separated by commas: the document element, the attribute, the members <c>ID</c>,
        /// <c>XMLHttpRequest</c>, <c>userID2</c>, <c>Line2Address</c>, <c>X</c>, <c>z</c> and <c>WidgetList</c>, the
        /// item <c>Widget</c>, its member <c>SizeMM</c>, the member <c>KeyMap</c>, its key <c>FirstKey</c>, and the
        /// member <c>Channels</c>, whose items keep the name <c>rssFeed</c> that <c>[XmlRoot]</c> gives them.
        /// </param>
        /// <returns>The seed line, the document, and the lines that say the fast path and the reflection resolver agree.</returns>
        private static string Expected(string? property, string? element, string? attribute, string names)
        {
            var n = names.Split(',');
            var document = "<" + n[0] + " " + n[1] + "=\"a\"><" + n[2] + ">i</" + n[2] + "><" + n[3] + ">x</" + n[3] + "><" + n[4] + ">u</" + n[4] + ">"
                + "<" + n[5] + ">2</" + n[5] + "><" + n[6] + ">3</" + n[6] + "><" + n[7] + ">4</" + n[7] + ">"
                + "<" + n[8] + "><" + n[9] + "><" + n[10] + ">5</" + n[10] + "></" + n[9] + "></" + n[8] + ">"
                + "<" + n[11] + "><" + n[12] + ">6</" + n[12] + "></" + n[11] + ">"
                + "<" + n[13] + "><rssFeed/></" + n[13] + "></" + n[0] + ">";
            var read = "a,i,x,u,2,3,4,5," + n[12] + "=6,1";
            return "seed: " + (property ?? "null") + "," + (element ?? "null") + "," + (attribute ?? "null") + "\n"
                + document + "\nfast path: same\nreflection: same\n" + read + "\n" + read;
        }

        /// <summary>
        /// Compiles and runs <see cref="Program"/> with the given policies.
        /// </summary>
        /// <param name="property">The property naming policy, or null for none.</param>
        /// <param name="element">The element naming policy, or null for none.</param>
        /// <param name="attribute">The attribute naming policy, or null for none.</param>
        /// <returns>What the program returned.</returns>
        private static string Run(string? property, string? element, string? attribute)
        {
            var settings = new List<string>();
            var runtime = new List<string>();
            foreach (var (option, policy) in new[] { ("PropertyNamingPolicy", property), ("ElementNamingPolicy", element), ("AttributeNamingPolicy", attribute) })
            {
                if (policy is not null)
                {
                    settings.Add(option + " = XmlKnownNamingPolicy." + policy);
                    runtime.Add(option + " = XmlNamingPolicy." + policy);
                }
            }

            var program = Program.Replace("SETTINGS", string.Join(", ", settings)).Replace("RUNTIME", string.Join(", ", runtime));
            return XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + program + GeneratedProgram.Harness);
        }

        #endregion

    }

}
