using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// A converter that writes a <see cref="KindProduct"/> of any derived type as one text value, <c>book:title</c>,
    /// and reads the text back as the type it names.
    /// </summary>
    public sealed class KindProductTextConverter : XmlConverter<KindProduct>
    {

        #region Public Methods

        /// <inheritdoc />
        public override KindProduct? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var text = "";
            while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
            {
                text += reader.GetString();
            }

            var colon = text.IndexOf(':');
            var title = text[(colon + 1)..];
            return text[..colon] switch
            {
                "book" => new KindBook { Title = title },
                _ => new KindProduct { Title = title },
            };
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, KindProduct value, XmlSerializerOptions options)
        {
            writer.WriteStringValue((value is KindBook ? "book:" : "product:") + value.Title);
        }

        #endregion

    }

}
