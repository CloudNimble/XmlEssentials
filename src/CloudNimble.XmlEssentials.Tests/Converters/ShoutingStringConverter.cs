using System;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// A <see cref="string"/> converter whose output is easy to tell from the built-in one: it writes the string in
    /// upper case, and reads text as it is.
    /// </summary>
    public sealed class ShoutingStringConverter : XmlConverter<string>
    {

        #region Public Methods

        /// <inheritdoc />
        public override string? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var text = new StringBuilder();
            while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
            {
                text.Append(reader.GetString());
            }

            return text.ToString();
        }

        /// <inheritdoc />
        public override string? ReadLexical(ReadOnlySpan<byte> utf8, XmlSerializerOptions options)
        {
            return Encoding.UTF8.GetString(utf8);
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, string value, XmlSerializerOptions options)
        {
            writer.WriteStringValue(value.ToUpperInvariant());
        }

        #endregion

    }

}
