using System.Collections.Generic;
using CloudNimble.XmlEssentials.SourceGeneration;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The generator converts names when it compiles a context, with the rules the runtime library's
    /// <c>XmlNamingPolicy</c> uses when a program runs, which are those of <c>System.Text.Json.JsonNamingPolicy</c>.
    /// </summary>
    /// <remarks>
    /// The generator cannot call System.Text.Json, so the names are literal: each row is a name of the table
    /// <c>XmlNamingPolicyTests.Names</c> in the runtime tests, followed by what <c>JsonNamingPolicy</c> on .NET 11 gives
    /// for it under CamelCase, PascalCase, SnakeCaseLower, SnakeCaseUpper, KebabCaseLower and KebabCaseUpper. Those
    /// tests hold the runtime policies to the same names by calling System.Text.Json.
    /// </remarks>
    [TestClass]
    public class NamingPolicyTableTests
    {

        #region Fields

        private static readonly string[][] Table =
        [
            ["", "", "", "", "", "", ""],
            ["a", "a", "A", "a", "A", "a", "A"],
            ["A", "a", "A", "a", "A", "a", "A"],
            ["ID", "id", "Id", "id", "ID", "id", "ID"],
            ["Id", "id", "Id", "id", "ID", "id", "ID"],
            ["id", "id", "Id", "id", "ID", "id", "ID"],
            ["iD", "iD", "ID", "i_d", "I_D", "i-d", "I-D"],
            ["XMLHttpRequest", "xmlHttpRequest", "XmlHttpRequest", "xml_http_request", "XML_HTTP_REQUEST", "xml-http-request", "XML-HTTP-REQUEST"],
            ["userID2", "userID2", "UserId2", "user_id2", "USER_ID2", "user-id2", "USER-ID2"],
            ["Line2Address", "line2Address", "Line2Address", "line2_address", "LINE2_ADDRESS", "line2-address", "LINE2-ADDRESS"],
            ["SHA512Hash", "shA512Hash", "Sha512Hash", "sha512_hash", "SHA512_HASH", "sha512-hash", "SHA512-HASH"],
            ["IOStream", "ioStream", "IoStream", "io_stream", "IO_STREAM", "io-stream", "IO-STREAM"],
            ["URLs", "urLs", "UrLs", "ur_ls", "UR_LS", "ur-ls", "UR-LS"],
            ["ABC", "abc", "Abc", "abc", "ABC", "abc", "ABC"],
            ["ABCdef", "abCdef", "AbCdef", "ab_cdef", "AB_CDEF", "ab-cdef", "AB-CDEF"],
            ["aBC", "aBC", "ABc", "a_bc", "A_BC", "a-bc", "A-BC"],
            ["AbcDEF", "abcDEF", "AbcDef", "abc_def", "ABC_DEF", "abc-def", "ABC-DEF"],
            ["MyURLParser", "myURLParser", "MyUrlParser", "my_url_parser", "MY_URL_PARSER", "my-url-parser", "MY-URL-PARSER"],
            ["HTTP2Server", "httP2Server", "Http2Server", "http2_server", "HTTP2_SERVER", "http2-server", "HTTP2-SERVER"],
            ["X1Y", "x1Y", "X1Y", "x1_y", "X1_Y", "x1-y", "X1-Y"],
            ["x1Y", "x1Y", "X1Y", "x1_y", "X1_Y", "x1-y", "X1-Y"],
            ["x1", "x1", "X1", "x1", "X1", "x1", "X1"],
            ["1x", "1x", "1x", "1x", "1X", "1x", "1X"],
            ["12", "12", "12", "12", "12", "12", "12"],
            ["a1b2C3", "a1b2C3", "A1b2C3", "a1b2_c3", "A1B2_C3", "a1b2-c3", "A1B2-C3"],
            ["Version2_0", "version2_0", "Version2_0", "version2_0", "VERSION2_0", "version2_0", "VERSION2_0"],
            ["_x", "_x", "_X", "_x", "_X", "_x", "_X"],
            ["x_", "x_", "X_", "x_", "X_", "x_", "X_"],
            ["__x__", "__x__", "__X__", "__x__", "__X__", "__x__", "__X__"],
            ["a__b", "a__b", "A__B", "a__b", "A__B", "a__b", "A__B"],
            ["_Id", "_Id", "_Id", "_id", "_ID", "_id", "_ID"],
            ["Id_", "id_", "Id_", "id_", "ID_", "id_", "ID_"],
            ["my-name", "my-name", "My-Name", "my-name", "MY-NAME", "my-name", "MY-NAME"],
            ["-lead", "-lead", "-Lead", "-lead", "-LEAD", "-lead", "-LEAD"],
            ["trail-", "trail-", "Trail-", "trail-", "TRAIL-", "trail-", "TRAIL-"],
            ["a--b", "a--b", "A--B", "a--b", "A--B", "a--b", "A--B"],
            ["Kebab-Case", "kebab-Case", "Kebab-Case", "kebab-case", "KEBAB-CASE", "kebab-case", "KEBAB-CASE"],
            ["already_snake", "already_snake", "Already_Snake", "already_snake", "ALREADY_SNAKE", "already_snake", "ALREADY_SNAKE"],
            ["ALREADY_SNAKE", "alreadY_SNAKE", "Already_Snake", "already_snake", "ALREADY_SNAKE", "already_snake", "ALREADY_SNAKE"],
            ["First Name", "first Name", "FirstName", "first_name", "FIRST_NAME", "first-name", "FIRST-NAME"],
            [" lead", " lead", "Lead", "lead", "LEAD", "lead", "LEAD"],
            ["trail ", "trail ", "Trail", "trail", "TRAIL", "trail", "TRAIL"],
            ["a  b", "a  b", "AB", "a_b", "A_B", "a-b", "A-B"],
            ["A B", "a B", "AB", "a_b", "A_B", "a-b", "A-B"],
            ["ID Card", "id Card", "IdCard", "id_card", "ID_CARD", "id-card", "ID-CARD"],
            ["XML Http", "xml Http", "XmlHttp", "xml_http", "XML_HTTP", "xml-http", "XML-HTTP"],
            ["PascalCase", "pascalCase", "PascalCase", "pascal_case", "PASCAL_CASE", "pascal-case", "PASCAL-CASE"],
            ["camelCase", "camelCase", "CamelCase", "camel_case", "CAMEL_CASE", "camel-case", "CAMEL-CASE"],
            ["Ünïcode", "ünïcode", "Ünïcode", "ünïcode", "ÜNÏCODE", "ünïcode", "ÜNÏCODE"],
            ["ÜBER", "über", "Über", "über", "ÜBER", "über", "ÜBER"],
            ["straße", "straße", "Straße", "straße", "STRAßE", "straße", "STRAßE"],
            ["İstanbul", "İstanbul", "İstanbul", "İstanbul", "İSTANBUL", "İstanbul", "İSTANBUL"],
            ["ΣΑΣ", "σασ", "Σασ", "σασ", "ΣΑΣ", "σασ", "ΣΑΣ"],
            ["Αβγ", "αβγ", "Αβγ", "αβγ", "ΑΒΓ", "αβγ", "ΑΒΓ"],
            ["ǅungla", "ǅungla", "ǅUngla", "ǅungla", "ǅUNGLA", "ǅungla", "ǅUNGLA"],
            ["µUnit", "µUnit", "ΜUnit", "µ_unit", "Μ_UNIT", "µ-unit", "Μ-UNIT"],
            ["ÀÉÎ", "àéî", "Àéî", "àéî", "ÀÉÎ", "àéî", "ÀÉÎ"],
            ["𝒜bc", "𝒜bc", "𝒜Bc", "𝒜bc", "𝒜BC", "𝒜bc", "𝒜BC"],
            ["a𝒜b", "a𝒜b", "A𝒜B", "a𝒜b", "A𝒜B", "a𝒜b", "A𝒜B"],
            ["Ab𝒜", "ab𝒜", "Ab𝒜", "ab𝒜", "AB𝒜", "ab𝒜", "AB𝒜"],
            ["A.B", "a.B", "A.B", "a.b", "A.B", "a.b", "A.B"],
            ["a.b", "a.b", "A.B", "a.b", "A.B", "a.b", "A.B"],
            ["a·b", "a·b", "A·B", "a·b", "A·B", "a·b", "A·B"],
            ["中文Name", "中文Name", "中文Name", "中文name", "中文NAME", "中文name", "中文NAME"],
            ["Name中文", "name中文", "Name中文", "name中文", "NAME中文", "name中文", "NAME中文"],
            ["aʰB", "aʰB", "AʰB", "aʰb", "AʰB", "aʰb", "AʰB"],
            ["éCole", "éCole", "ÉCole", "école", "ÉCOLE", "école", "ÉCOLE"],
            ["ⅫGate", "ⅫGate", "ⅫGate", "Ⅻgate", "ⅫGATE", "Ⅻgate", "ⅫGATE"],
            ["a+b", "a+b", "A+B", "a+b", "A+B", "a+b", "A+B"],
            ["A\u2028B", "a\u2028B", "A\u2028B", "a\u2028b", "A\u2028B", "a\u2028b", "A\u2028B"],
            ["x­Y", "x­Y", "X­Y", "x­y", "X­Y", "x­y", "X­Y"],
            ["Ab", "Ab", "Ab", "ab", "AB", "ab", "AB"],
        ];

        #endregion

        #region Public Methods

        [TestMethod]
        public void Convert_GivesTheNamesOfJsonNamingPolicy_ForEveryNameOfTheTable()
        {
            KnownNamingPolicy[] policies =
            [
                KnownNamingPolicy.CamelCase, KnownNamingPolicy.PascalCase, KnownNamingPolicy.SnakeCaseLower,
                KnownNamingPolicy.SnakeCaseUpper, KnownNamingPolicy.KebabCaseLower, KnownNamingPolicy.KebabCaseUpper,
            ];
            var differences = new List<string>();
            foreach (var row in Table)
            {
                for (var i = 0; i < policies.Length; i++)
                {
                    if (Naming.Convert(row[0], policies[i]) is var converted && converted != row[i + 1])
                    {
                        differences.Add($"{policies[i]}({row[0]}) = {converted}, expected {row[i + 1]}");
                    }
                }
            }

            differences.Should().BeEmpty();
        }

        #endregion

    }

}
