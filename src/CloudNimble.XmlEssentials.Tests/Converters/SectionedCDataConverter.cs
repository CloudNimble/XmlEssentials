using System;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// Writes a string as CDATA sections of its own, cut where the string holds <c>]]&gt;</c>, and reads the text and
    /// sections of an element back as one string.
    /// </summary>
    public sealed class SectionedCDataConverter : XmlConverter<string>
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
            var rest = value.AsSpan();
            int terminator;
            while ((terminator = rest.IndexOf("]]>")) >= 0)
            {
                writer.WriteCData(rest[..(terminator + 2)]);
                rest = rest[(terminator + 2)..];
            }

            writer.WriteCData(rest);
        }

        #endregion

    }

}
