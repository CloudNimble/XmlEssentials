using System;
using System.Text;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Converts CLR names to XML local names using the source-generation naming policy.
    /// </summary>
    internal static class Naming
    {

        #region Fields

        /// <summary>
        /// The namespace every namespace declaration is in.
        /// </summary>
        private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

        #endregion

        #region Public Methods

        /// <summary>
        /// Applies <paramref name="policy"/> to <paramref name="name"/>.
        /// </summary>
        /// <param name="name">The CLR name.</param>
        /// <param name="policy">The policy.</param>
        /// <returns>The XML local name.</returns>
        internal static string Convert(string name, KnownNamingPolicy policy)
        {
            return policy switch
            {
                KnownNamingPolicy.CamelCase => ToCamel(name),
                KnownNamingPolicy.SnakeCaseLower => ToSeparated(name, '_', WordCasing.Lower),
                KnownNamingPolicy.SnakeCaseUpper => ToSeparated(name, '_', WordCasing.Upper),
                KnownNamingPolicy.KebabCaseLower => ToSeparated(name, '-', WordCasing.Lower),
                KnownNamingPolicy.KebabCaseUpper => ToSeparated(name, '-', WordCasing.Upper),
                KnownNamingPolicy.PascalCase => ToSeparated(name, null, WordCasing.Pascal),
                _ => name,
            };
        }

        /// <summary>
        /// Returns the namespace declaration an attribute with no prefix is, or null when it is an ordinary attribute.
        /// </summary>
        /// <param name="localName">The local name of the attribute.</param>
        /// <param name="namespaceUri">The namespace URI of the attribute, or empty for none.</param>
        /// <returns>
        /// <c>xmlns</c> for <c>xmlns</c> in no namespace or in the <c>xmlns</c> namespace, <c>xmlns:</c> and the local name for
        /// any other name in the <c>xmlns</c> namespace, and null otherwise.
        /// </returns>
        /// <remarks>
        /// Namespaces in XML, section 3: such an attribute declares a namespace and is not a value. This is the rule the runtime
        /// writer applies (<c>Utf8XmlWriter.IsDeclarationName</c>) and the runtime binder refuses a member by.
        /// </remarks>
        internal static string? DeclarationName(string localName, string namespaceUri)
        {
            if (namespaceUri == XmlnsNamespace)
            {
                return localName == "xmlns" ? localName : "xmlns:" + localName;
            }

            return namespaceUri.Length == 0 && localName == "xmlns" ? localName : null;
        }

        /// <summary>
        /// Returns <paramref name="name"/> as it is written where C# expects an identifier.
        /// </summary>
        /// <param name="name">The name of a member, as its symbol or the schema gives it.</param>
        /// <returns>
        /// The name, with <c>@</c> before it when it is a reserved C# keyword. An XML name such as <c>class</c>,
        /// <c>default</c> or <c>public</c> is a member name like any other, and <c>@</c> makes it one in C#.
        /// </returns>
        internal static string Identifier(string name)
        {
            return Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetKeywordKind(name) is Microsoft.CodeAnalysis.CSharp.SyntaxKind.None ? name : "@" + name;
        }

        /// <summary>
        /// Returns whether <paramref name="name"/> is a valid unprefixed XML Name.
        /// </summary>
        /// <param name="name">The local name.</param>
        /// <returns><see langword="true"/> when the name can be an element or attribute.</returns>
        internal static bool IsXmlName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            if (!IsNameStart(name[0]))
            {
                return false;
            }

            for (var i = 1; i < name.Length; i++)
            {
                if (!IsNameChar(name[i]))
                {
                    return false;
                }
            }

            return true;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Camel-cases <paramref name="name"/> as <c>XmlNamingPolicy.CamelCase</c> and
        /// <c>System.Text.Json.JsonNamingPolicy.CamelCase</c> do: the leading run of uppercase letters is lowercased,
        /// except the last of a run that a lowercase character follows.
        /// </summary>
        /// <param name="name">The source name.</param>
        /// <returns>The camel-cased name: <c>ID</c> is <c>id</c>, <c>XMLHttpRequest</c> is <c>xmlHttpRequest</c>.</returns>
        internal static string ToCamel(string name)
        {
            if (name.Length == 0 || !char.IsUpper(name[0]))
            {
                return name;
            }

            var chars = name.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (i == 1 && !char.IsUpper(chars[i]))
                {
                    break;
                }

                // The run ends before a character that is not uppercase; a letter before a space is lowercased first.
                if (i > 0 && i + 1 < chars.Length && !char.IsUpper(chars[i + 1]))
                {
                    if (chars[i + 1] == ' ')
                    {
                        chars[i] = char.ToLowerInvariant(chars[i]);
                    }

                    break;
                }

                chars[i] = char.ToLowerInvariant(chars[i]);
            }

            return new string(chars);
        }

        /// <summary>
        /// Uppercases the first character, as the name of a context made from a schema file starts.
        /// </summary>
        /// <param name="name">The source name.</param>
        /// <returns>The name with its first character uppercase.</returns>
        internal static string ToUpperFirst(string name)
        {
            // The one caller passes a name XsdParser.Sanitize made, which is never empty.
            if (char.IsUpper(name[0]))
            {
                return name;
            }

            var chars = name.ToCharArray();
            chars[0] = char.ToUpperInvariant(chars[0]);
            return new string(chars);
        }

        /// <summary>
        /// Splits <paramref name="name"/> into words and joins them, as <c>XmlNamingPolicy.ToSeparated</c> and the
        /// separator policies of <c>System.Text.Json</c> do.
        /// </summary>
        /// <param name="name">The source name.</param>
        /// <param name="separator">The character between words, or <see langword="null"/> to join them with none.</param>
        /// <param name="casing">How the letters of each word are cased.</param>
        /// <returns>The converted name.</returns>
        /// <remarks>
        /// A word starts at an uppercase letter after a lowercase letter, a digit or a space, and at the last of a run
        /// of uppercase letters that a lowercase letter follows. Spaces at the start and the end are dropped and spaces
        /// between words become one separator. Any other character is written as it is and starts the next word
        /// without a separator.
        /// </remarks>
        internal static string ToSeparated(string name, char? separator, WordCasing casing)
        {
            var builder = new StringBuilder(name.Length + (name.Length / 4));
            var state = WordState.NotStarted;
            for (var i = 0; i < name.Length; i++)
            {
                var current = name[i];
                var category = char.GetUnicodeCategory(current);
                if (category is System.Globalization.UnicodeCategory.UppercaseLetter)
                {
                    var isWordBoundary = state is not WordState.UppercaseLetter
                        || (i + 1 < name.Length && char.IsLower(name[i + 1]));
                    if (isWordBoundary && state is not WordState.NotStarted && separator is { } between)
                    {
                        builder.Append(between);
                    }

                    builder.Append(casing switch
                    {
                        WordCasing.Lower => char.ToLowerInvariant(current),
                        WordCasing.Pascal => isWordBoundary ? current : char.ToLowerInvariant(current),
                        _ => current,
                    });
                    state = WordState.UppercaseLetter;
                }
                else if (category is System.Globalization.UnicodeCategory.LowercaseLetter or System.Globalization.UnicodeCategory.DecimalDigitNumber)
                {
                    var isWordStart = state is WordState.SpaceSeparator or WordState.NotStarted;
                    if (state is WordState.SpaceSeparator && separator is { } joined)
                    {
                        builder.Append(joined);
                    }

                    builder.Append(category is System.Globalization.UnicodeCategory.LowercaseLetter
                        ? casing switch
                        {
                            WordCasing.Upper => char.ToUpperInvariant(current),
                            WordCasing.Pascal when isWordStart => char.ToUpperInvariant(current),
                            _ => current,
                        }
                        : current);
                    state = WordState.LowercaseLetterOrDigit;
                }
                else if (category is System.Globalization.UnicodeCategory.SpaceSeparator)
                {
                    // Spaces are dropped; between words they become one separator, written before the next word.
                    if (state is not WordState.NotStarted)
                    {
                        state = WordState.SpaceSeparator;
                    }
                }
                else
                {
                    builder.Append(current);
                    state = WordState.NotStarted;
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Returns whether <paramref name="name"/> is an ASCII NCName (no colon), suitable for a prebuilt UTF-8 leaf tag.
        /// </summary>
        /// <param name="name">The local name.</param>
        /// <returns><see langword="true"/> when a <c>&lt;name&gt;</c> UTF-8 literal is valid.</returns>
        internal static bool IsAsciiNcName(string name)
        {
            if (name.Length == 0 || name[0] is ':' || !IsNameStart(name[0]) || name[0] > 0x7F)
            {
                return false;
            }

            for (var i = 1; i < name.Length; i++)
            {
                var c = name[i];
                if (c is ':' || c > 0x7F || !IsNameChar(c))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Returns whether <paramref name="c"/> can start an XML Name.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <returns><see langword="true"/> for a NameStartChar.</returns>
        internal static bool IsNameStart(char c)
        {
            return c is ':' or '_' || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        /// <summary>
        /// Returns whether <paramref name="c"/> can continue an XML Name.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <returns><see langword="true"/> for a NameChar.</returns>
        internal static bool IsNameChar(char c)
        {
            return IsNameStart(c) || c is '-' or '.' || (c >= '0' && c <= '9');
        }

        #endregion

    }

}
