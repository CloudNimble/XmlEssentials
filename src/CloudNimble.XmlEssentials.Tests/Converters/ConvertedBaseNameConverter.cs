using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// A converter that writes a <see cref="ConvertedBase"/>, of whatever runtime type, as its name, and reads the
    /// name back into a new base.
    /// </summary>
    public sealed class ConvertedBaseNameConverter : XmlConverter<ConvertedBase>
    {

        #region Public Methods

        /// <inheritdoc />
        public override ConvertedBase? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var value = new ConvertedBase();
            while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
            {
                value.Name = reader.GetString();
            }

            return value;
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, ConvertedBase value, XmlSerializerOptions options)
        {
            writer.WriteStringValue(value.Name);
        }

        #endregion

    }

}
