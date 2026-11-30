using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// An <see cref="int"/> converter that writes markup around the number: an element, an attribute, a comment or a
    /// processing instruction, as text content can hold and a CDATA section cannot.
    /// </summary>
    public sealed class MarkupInt32Converter : XmlConverter<int>
    {

        #region Fields

        private readonly XmlTokenType _markup;

        #endregion

        #region Constructors

        /// <summary>
        /// Creates a converter that writes <paramref name="markup"/>.
        /// </summary>
        /// <param name="markup">
        /// <see cref="XmlTokenType.StartElement"/>, <see cref="XmlTokenType.Attribute"/>, <see cref="XmlTokenType.Comment"/>
        /// or <see cref="XmlTokenType.ProcessingInstruction"/>.
        /// </param>
        public MarkupInt32Converter(XmlTokenType markup)
        {
            _markup = markup;
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public override int Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            reader.Skip();
            return 0;
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, int value, XmlSerializerOptions options)
        {
            switch (_markup)
            {
                case XmlTokenType.StartElement:
                    writer.WriteStartElement("b");
                    writer.WriteNumberValue(value);
                    writer.WriteEndElement();
                    return;
                case XmlTokenType.Attribute:
                    writer.WriteAttributeNumber("n", value);
                    return;
                case XmlTokenType.Comment:
                    writer.WriteNumberValue(value);
                    writer.WriteComment("note");
                    return;
                default:
                    writer.WriteNumberValue(value);
                    writer.WriteProcessingInstruction("pi", "data");
                    return;
            }
        }

        #endregion

    }

}
