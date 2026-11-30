using System;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Defines the core behavior of policies that convert CLR type and member names to XML local names and provides a base for derived classes.
    /// </summary>
    /// <remarks>
    /// Each built-in policy gives the name the <c>System.Text.Json.JsonNamingPolicy</c> of the same name gives, for every
    /// input, and a source-generated context gives the same names when it is compiled. A <see langword="null"/> policy on
    /// <see cref="XmlSerializerOptions"/> leaves names unchanged, as it does in System.Text.Json.
    /// </remarks>
    public abstract class XmlNamingPolicy
    {

        #region Public Properties

        /// <summary>
        /// Gets the naming policy for camel-casing.
        /// </summary>
        /// <value>
        /// A naming policy that lowercases the leading run of uppercase letters of a name, as
        /// <c>JsonNamingPolicy.CamelCase</c> does: <c>ID</c> is <c>id</c> and <c>XMLHttpRequest</c> is <c>xmlHttpRequest</c>.
        /// </value>
        public static XmlNamingPolicy CamelCase { get; } = new XmlCamelCaseNamingPolicy();

        /// <summary>
        /// Gets the naming policy for lowercase kebab-casing.
        /// </summary>
        /// <value>
        /// A naming policy that separates the words of a name with <c>-</c> and lowercases every letter, as
        /// <c>JsonNamingPolicy.KebabCaseLower</c> does: <c>XMLHttpRequest</c> is <c>xml-http-request</c>.
        /// </value>
        public static XmlNamingPolicy KebabCaseLower { get; } = new XmlKebabCaseLowerNamingPolicy();

        /// <summary>
        /// Gets the naming policy for uppercase kebab-casing.
        /// </summary>
        /// <value>
        /// A naming policy that separates the words of a name with <c>-</c> and uppercases every letter, as
        /// <c>JsonNamingPolicy.KebabCaseUpper</c> does: <c>XMLHttpRequest</c> is <c>XML-HTTP-REQUEST</c>.
        /// </value>
        public static XmlNamingPolicy KebabCaseUpper { get; } = new XmlKebabCaseUpperNamingPolicy();

        /// <summary>
        /// Gets the naming policy for Pascal-casing.
        /// </summary>
        /// <value>
        /// A naming policy that joins the words of a name with no separator, each with its first letter uppercase and the
        /// others lowercase, as <c>JsonNamingPolicy.PascalCase</c> does: <c>XMLHttpRequest</c> is <c>XmlHttpRequest</c>
        /// and <c>userID2</c> is <c>UserId2</c>.
        /// </value>
        public static XmlNamingPolicy PascalCase { get; } = new XmlPascalCaseNamingPolicy();

        /// <summary>
        /// Gets the naming policy for lowercase snake-casing.
        /// </summary>
        /// <value>
        /// A naming policy that separates the words of a name with <c>_</c> and lowercases every letter, as
        /// <c>JsonNamingPolicy.SnakeCaseLower</c> does: <c>Line2Address</c> is <c>line2_address</c>.
        /// </value>
        public static XmlNamingPolicy SnakeCaseLower { get; } = new XmlSnakeCaseLowerNamingPolicy();

        /// <summary>
        /// Gets the naming policy for uppercase snake-casing.
        /// </summary>
        /// <value>
        /// A naming policy that separates the words of a name with <c>_</c> and uppercases every letter, as
        /// <c>JsonNamingPolicy.SnakeCaseUpper</c> does: <c>Line2Address</c> is <c>LINE2_ADDRESS</c>.
        /// </value>
        public static XmlNamingPolicy SnakeCaseUpper { get; } = new XmlSnakeCaseUpperNamingPolicy();

        #endregion

        #region Constructors

        /// <summary>
        /// Called from constructors in derived classes to initialize the <see cref="XmlNamingPolicy"/> class.
        /// </summary>
        protected XmlNamingPolicy()
        {
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// When overridden in a derived class, converts the specified CLR name to an XML local name according to the policy.
        /// </summary>
        /// <param name="name">The CLR name to convert.</param>
        /// <returns>
        /// The converted XML local name.
        /// </returns>
        public abstract string ConvertName(string name);

        #endregion

        #region Private Methods

        /// <summary>
        /// Camel-cases <paramref name="name"/> as <c>System.Text.Json.JsonNamingPolicy.CamelCase</c> does: the leading
        /// run of uppercase letters is lowercased, except the last of a run that a lowercase character follows.
        /// </summary>
        /// <param name="name">The source name.</param>
        /// <returns>The camel-cased name: <c>ID</c> is <c>id</c>, <c>XMLHttpRequest</c> is <c>xmlHttpRequest</c>.</returns>
        internal static string ToCamel(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (name.Length == 0 || !char.IsUpper(name[0]))
            {
                return name;
            }

            return string.Create(name.Length, name, static (chars, value) =>
            {
                value.AsSpan().CopyTo(chars);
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
            });
        }

        /// <summary>
        /// Splits <paramref name="name"/> into words and joins them, as the separator policies of
        /// <c>System.Text.Json</c> do.
        /// </summary>
        /// <param name="name">The source name.</param>
        /// <param name="separator">The character between words, or <see langword="null"/> to join them with none.</param>
        /// <param name="casing">How the letters of each word are cased.</param>
        /// <returns>The converted name.</returns>
        /// <remarks>
        /// A word starts at an uppercase letter after a lowercase letter, a digit or a space, and at the last of a run
        /// of uppercase letters that a lowercase letter follows: <c>XMLHttpRequest</c> is <c>xml_http_request</c>, and
        /// a digit stays with the word before it, so <c>Line2Address</c> is <c>line2_address</c>. Spaces at the start
        /// and the end are dropped and spaces between words become one separator. Any other character, a separator, a
        /// punctuation mark or half of a surrogate pair among them, is written as it is and starts the next word
        /// without a separator.
        /// </remarks>
        internal static string ToSeparated(string name, char? separator, XmlWordCasing casing)
        {
            ArgumentNullException.ThrowIfNull(name);
            var builder = new System.Text.StringBuilder(name.Length + (name.Length / 4));
            var state = XmlWordState.NotStarted;
            for (var i = 0; i < name.Length; i++)
            {
                var current = name[i];
                var category = char.GetUnicodeCategory(current);
                if (category is System.Globalization.UnicodeCategory.UppercaseLetter)
                {
                    var isWordBoundary = state is not XmlWordState.UppercaseLetter
                        || (i + 1 < name.Length && char.IsLower(name[i + 1]));
                    if (isWordBoundary && state is not XmlWordState.NotStarted && separator is { } between)
                    {
                        builder.Append(between);
                    }

                    builder.Append(casing switch
                    {
                        XmlWordCasing.Lower => char.ToLowerInvariant(current),
                        XmlWordCasing.Pascal => isWordBoundary ? current : char.ToLowerInvariant(current),
                        _ => current,
                    });
                    state = XmlWordState.UppercaseLetter;
                }
                else if (category is System.Globalization.UnicodeCategory.LowercaseLetter or System.Globalization.UnicodeCategory.DecimalDigitNumber)
                {
                    var isWordStart = state is XmlWordState.SpaceSeparator or XmlWordState.NotStarted;
                    if (state is XmlWordState.SpaceSeparator && separator is { } joined)
                    {
                        builder.Append(joined);
                    }

                    builder.Append(category is System.Globalization.UnicodeCategory.LowercaseLetter
                        ? casing switch
                        {
                            XmlWordCasing.Upper => char.ToUpperInvariant(current),
                            XmlWordCasing.Pascal when isWordStart => char.ToUpperInvariant(current),
                            _ => current,
                        }
                        : current);
                    state = XmlWordState.LowercaseLetterOrDigit;
                }
                else if (category is System.Globalization.UnicodeCategory.SpaceSeparator)
                {
                    // Spaces are dropped; between words they become one separator, written before the next word.
                    if (state is not XmlWordState.NotStarted)
                    {
                        state = XmlWordState.SpaceSeparator;
                    }
                }
                else
                {
                    builder.Append(current);
                    state = XmlWordState.NotStarted;
                }
            }

            return builder.ToString();
        }

        #endregion

    }

}
