using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// A converter that writes a <see cref="KeyedNode"/> as its name only, and reads the name back into a new node.
    /// </summary>
    public sealed class KeyedNodeNameConverter : XmlConverter<KeyedNode>
    {

        #region Public Methods

        /// <inheritdoc />
        public override KeyedNode? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var node = new KeyedNode();
            while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
            {
                node.Name = reader.GetString();
            }

            return node;
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, KeyedNode value, XmlSerializerOptions options)
        {
            writer.WriteStringValue(value.Name);
        }

        #endregion

    }

}
