using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// A converter that writes the target of a <see cref="NodeLink"/> in a <c>Target</c> element, handing it to the
    /// converter the options give <see cref="LinkedNode"/>.
    /// </summary>
    public sealed class NodeLinkConverter : XmlConverter<NodeLink>
    {

        #region Public Methods

        /// <inheritdoc />
        public override NodeLink? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var link = new NodeLink();
            while (reader.Read() && reader.TokenType is not XmlTokenType.EndElement)
            {
                if (reader.TokenType is XmlTokenType.StartElement)
                {
                    link.Target = options.GetTypeInfo<LinkedNode>().Converter.Read(ref reader, typeof(LinkedNode), options);
                }
            }

            return link;
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, NodeLink value, XmlSerializerOptions options)
        {
            writer.WriteStartElement("Target");
            options.GetTypeInfo<LinkedNode>().Converter.Write(writer, value.Target!, options);
            writer.WriteEndElement();
        }

        #endregion

    }

}
