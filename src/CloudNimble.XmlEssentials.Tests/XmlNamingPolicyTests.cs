using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using CloudNimble.Text.Xml;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Each built-in <see cref="XmlNamingPolicy"/> gives the name the <see cref="JsonNamingPolicy"/> of the same name gives,
    /// for every input.
    /// </summary>
    [TestClass]
    public class XmlNamingPolicyTests
    {

        #region Fields

        /// <summary>
        /// Names that exercise every rule of the policies: acronyms, digits at every position, single letters,
        /// underscores, hyphens and spaces at the start, the end and in a row, letters outside ASCII, surrogate pairs,
        /// names already in a separated form, and the empty name.
        /// </summary>
        internal static readonly string[] Names =
        [
            "", "a", "A", "ID", "Id", "id", "iD", "XMLHttpRequest", "userID2", "Line2Address", "SHA512Hash", "IOStream", "URLs",
            "ABC", "ABCdef", "aBC", "AbcDEF", "MyURLParser", "HTTP2Server", "X1Y", "x1Y", "x1", "1x", "12", "a1b2C3", "Version2_0",
            "_x", "x_", "__x__", "a__b", "_Id", "Id_", "my-name", "-lead", "trail-", "a--b", "Kebab-Case", "already_snake", "ALREADY_SNAKE",
            "First Name", " lead", "trail ", "a  b", "A B", "ID Card", "XML Http",
            "PascalCase", "camelCase", "Ünïcode", "ÜBER", "straße", "İstanbul", "ΣΑΣ", "Αβγ", "ǅungla", "µUnit", "ÀÉÎ",
            "𝒜bc", "a𝒜b", "Ab𝒜", "A.B", "a.b", "a·b",
            "中文Name", "Name中文", "aʰB", "éCole", "ⅫGate", "a+b", "A\u2028B", "x­Y", "Ab",
        ];

        #endregion

        #region Public Methods

        [TestMethod]
        public void EveryPolicy_GivesTheNameJsonNamingPolicyGives_ForEveryNameOfTheTable()
        {
            var differences = new List<string>();
            foreach (var (name, xml, json) in Policies())
            {
                foreach (var input in Names)
                {
                    if (xml.ConvertName(input) is var ours && json.ConvertName(input) is var theirs && ours != theirs)
                    {
                        differences.Add($"{name}({input}) = {ours}, JSON {theirs}");
                    }
                }
            }

            differences.Should().BeEmpty();
        }

        [TestMethod]
        public void EveryPolicy_GivesTheNameJsonNamingPolicyGives_ForRandomIdentifiers()
        {
            // Identifiers made of the characters the rules tell apart, with a fixed seed so a failure can be repeated.
            const string alphabet = "aAbBxXyYzZ019_- éÉßΣσ";
            var random = new Random(20261129);
            var differences = new List<string>();
            for (var n = 0; n < 5000; n++)
            {
                var input = new StringBuilder();
                for (var length = random.Next(1, 13); input.Length < length;)
                {
                    input.Append(alphabet[random.Next(alphabet.Length)]);
                }

                foreach (var (name, xml, json) in Policies())
                {
                    if (xml.ConvertName(input.ToString()) is var ours && json.ConvertName(input.ToString()) is var theirs && ours != theirs)
                    {
                        differences.Add($"{name}({input}) = {ours}, JSON {theirs}");
                    }
                }
            }

            differences.Should().BeEmpty();
        }

        [TestMethod]
        public void EveryPolicy_GivesTheNamesOfTheRule()
        {
            string[] inputs = ["ID", "XMLHttpRequest", "userID2", "Line2Address", "SHA512Hash", "IOStream", "First Name", "a__b", "my-name", "Ünïcode", ""];
            string Row(XmlNamingPolicy policy) => string.Join(" ", inputs.Select(input => "[" + policy.ConvertName(input) + "]"));

            Row(XmlNamingPolicy.CamelCase).Should().Be("[id] [xmlHttpRequest] [userID2] [line2Address] [shA512Hash] [ioStream] [first Name] [a__b] [my-name] [ünïcode] []");
            Row(XmlNamingPolicy.PascalCase).Should().Be("[Id] [XmlHttpRequest] [UserId2] [Line2Address] [Sha512Hash] [IoStream] [FirstName] [A__B] [My-Name] [Ünïcode] []");
            Row(XmlNamingPolicy.SnakeCaseLower).Should().Be("[id] [xml_http_request] [user_id2] [line2_address] [sha512_hash] [io_stream] [first_name] [a__b] [my-name] [ünïcode] []");
            Row(XmlNamingPolicy.SnakeCaseUpper).Should().Be("[ID] [XML_HTTP_REQUEST] [USER_ID2] [LINE2_ADDRESS] [SHA512_HASH] [IO_STREAM] [FIRST_NAME] [A__B] [MY-NAME] [ÜNÏCODE] []");
            Row(XmlNamingPolicy.KebabCaseLower).Should().Be("[id] [xml-http-request] [user-id2] [line2-address] [sha512-hash] [io-stream] [first-name] [a__b] [my-name] [ünïcode] []");
            Row(XmlNamingPolicy.KebabCaseUpper).Should().Be("[ID] [XML-HTTP-REQUEST] [USER-ID2] [LINE2-ADDRESS] [SHA512-HASH] [IO-STREAM] [FIRST-NAME] [A__B] [MY-NAME] [ÜNÏCODE] []");
        }

        [TestMethod]
        public void EveryPolicy_RefusesANullName()
        {
            foreach (var (_, xml, _) in Policies())
            {
                FluentActions.Invoking(() => xml.ConvertName(null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("name");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns each built-in policy with the System.Text.Json policy of the same name.
        /// </summary>
        /// <returns>The name and the two policies.</returns>
        /// <remarks>
        /// <see cref="JsonNamingPolicy"/> has a Pascal-case policy from .NET 11. On .NET 10 this policy is held to the
        /// names of <see cref="EveryPolicy_GivesTheNamesOfTheRule"/>, which are the ones .NET 11 gives.
        /// </remarks>
        private static IEnumerable<(string Name, XmlNamingPolicy Xml, JsonNamingPolicy Json)> Policies()
        {
            yield return (nameof(XmlNamingPolicy.CamelCase), XmlNamingPolicy.CamelCase, JsonNamingPolicy.CamelCase);
            yield return (nameof(XmlNamingPolicy.SnakeCaseLower), XmlNamingPolicy.SnakeCaseLower, JsonNamingPolicy.SnakeCaseLower);
            yield return (nameof(XmlNamingPolicy.SnakeCaseUpper), XmlNamingPolicy.SnakeCaseUpper, JsonNamingPolicy.SnakeCaseUpper);
            yield return (nameof(XmlNamingPolicy.KebabCaseLower), XmlNamingPolicy.KebabCaseLower, JsonNamingPolicy.KebabCaseLower);
            yield return (nameof(XmlNamingPolicy.KebabCaseUpper), XmlNamingPolicy.KebabCaseUpper, JsonNamingPolicy.KebabCaseUpper);
#if NET11_0_OR_GREATER
            yield return (nameof(XmlNamingPolicy.PascalCase), XmlNamingPolicy.PascalCase, JsonNamingPolicy.PascalCase);
#endif
        }

        #endregion

    }

}
