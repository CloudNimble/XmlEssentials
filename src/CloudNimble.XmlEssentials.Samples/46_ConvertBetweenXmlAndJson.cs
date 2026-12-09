using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using CloudNimble.XmlEssentials.Samples.Models.Migration;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 46: converts a delivery from XML to JSON and from JSON to XML with <c>System.Text.Json</c> and XmlEssentials,
    /// through a type both serializers map and through the two mutable trees.
    /// </summary>
    public static class ConvertBetweenXmlAndJson
    {

        #region Fields

        /// <summary>
        /// The JSON options of this sample, created once and reused.
        /// </summary>
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            NewLine = "\n",
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        };

        /// <summary>
        /// The XML options of this sample, created once and reused. They mirror the JSON options.
        /// </summary>
        private static readonly XmlSerializerOptions s_xmlOptions = new(XmlSerializerDefaults.Web)
        {
            NewLine = "\n",
            WriteIndented = true,
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Converts a delivery from XML to JSON through a type that both serializers map. A nil document becomes JSON
        /// <c>null</c>.
        /// </summary>
        /// <param name="xmlPath">The path of the XML delivery, such as <c>artifacts/shipping/delivery-1042.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string xmlPath, TextWriter output)
        {
            Delivery? delivery = XmlSerializer.Deserialize<Delivery>(File.ReadAllBytes(xmlPath), s_xmlOptions);

            string json = JsonSerializer.Serialize(delivery, s_jsonOptions);
            output.WriteLine(json);
        }

        /// <summary>
        /// Converts a delivery from JSON to XML through a type that both serializers map. JSON <c>null</c> becomes a nil
        /// document.
        /// </summary>
        /// <param name="jsonPath">The path of the JSON delivery, such as <c>artifacts/shipping/delivery-1042.json</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void JsonToXml(string jsonPath, TextWriter output)
        {
            Delivery? delivery = JsonSerializer.Deserialize<Delivery>(File.ReadAllBytes(jsonPath), s_jsonOptions);

            string xml = XmlSerializer.Serialize(delivery, s_xmlOptions);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Converts a UTF-8 XML delivery to a UTF-8 JSON body with source-generated metadata, which needs no reflection and no
        /// string of either document.
        /// </summary>
        /// <param name="xmlPath">The path of the XML delivery, such as <c>artifacts/shipping/delivery-1042.xml</c>.</param>
        /// <param name="jsonBody">The body that receives the JSON.</param>
        public static void SourceGenerated(string xmlPath, Stream jsonBody)
        {
            Delivery? delivery = XmlSerializer.Deserialize(File.ReadAllBytes(xmlPath), DeliveryXmlContext.Default.Delivery);

            JsonSerializer.Serialize(jsonBody, delivery, DeliveryJsonContext.Default.Delivery);
        }

        /// <summary>
        /// Converts XML to JSON with no type, by walking an <see cref="XmlNode"/> tree into a <see cref="JsonNode"/> tree.
        /// </summary>
        /// <param name="xmlPath">The path of an XML document, such as <c>artifacts/shipping/delivery-1042.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void TreeToJson(string xmlPath, TextWriter output)
        {
            var root = (XmlElementNode)XmlNode.Parse(File.ReadAllText(xmlPath));

            var json = new JsonObject { [root.LocalName] = ToJson(root) };
            output.WriteLine(json.ToJsonString(s_jsonOptions));
        }

        /// <summary>
        /// Converts JSON to XML with no type, by walking a <see cref="JsonNode"/> tree into an <see cref="XmlNode"/> tree.
        /// </summary>
        /// <param name="jsonPath">The path of a JSON document, such as <c>artifacts/shipping/delivery-1042.json</c>.</param>
        /// <param name="rootName">The name of the document element, which JSON doesn't have.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void TreeToXml(string jsonPath, string rootName, TextWriter output)
        {
            JsonNode json = JsonNode.Parse(File.ReadAllBytes(jsonPath))
                ?? throw new InvalidDataException("The file holds JSON null.");
            XmlElementNode root = ToXml(rootName, json);

            var buffer = new ArrayBufferWriter<byte>();
            using (var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { Indented = true, NewLine = "\n", OmitXmlDeclaration = true }))
            {
                root.WriteTo(writer);
            }

            output.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Adds a value to a JSON object under a name, turning the property into an array when the name repeats.
        /// </summary>
        /// <param name="json">The object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The value.</param>
        private static void Append(JsonObject json, string name, JsonNode? value)
        {
            if (!json.TryGetPropertyValue(name, out JsonNode? existing))
            {
                json[name] = value;
                return;
            }

            if (existing is not JsonArray array)
            {
                // The second element of this name: the property becomes an array, where the first one was.
                array = [];
                json[name] = array;
                array.Add(existing);
            }

            array.Add(value);
        }

        /// <summary>
        /// Returns the text that XML holds for a JSON value: a string as it is, and anything else as its JSON text.
        /// </summary>
        /// <param name="value">The JSON value.</param>
        /// <returns>The text.</returns>
        private static string Text(JsonNode value)
        {
            return value.GetValueKind() is JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
        }

        /// <summary>
        /// Converts an element to a JSON value: a string for an element that holds only text, <see langword="null"/>
        /// for an empty element, and otherwise an object with an <c>@</c> property for each attribute and a <c>#text</c>
        /// property for text beside child elements.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <returns>The JSON value.</returns>
        private static JsonNode? ToJson(XmlElementNode element)
        {
            if (element.Attributes.Count == 0 && !element.Children.OfType<XmlElementNode>().Any())
            {
                return element.Children.Count == 0 ? null : element.InnerText;
            }

            var json = new JsonObject();
            foreach (XmlAttributeNode attribute in element.Attributes)
            {
                json["@" + attribute.LocalName] = attribute.Value;
            }

            var text = new StringBuilder();
            foreach (XmlNode child in element.Children)
            {
                if (child is XmlElementNode childElement)
                {
                    Append(json, childElement.LocalName, ToJson(childElement));
                }
                else if (child is XmlTextNode textNode)
                {
                    text.Append(textNode.Value);
                }
                else if (child is XmlCDataNode cdata)
                {
                    text.Append(cdata.Value);
                }
            }

            // Text between child elements is usually indentation. Text that says something is kept.
            if (!string.IsNullOrWhiteSpace(text.ToString()))
            {
                json["#text"] = text.ToString();
            }

            return json;
        }

        /// <summary>
        /// Converts a JSON value to an element with the given name: an attribute for each <c>@</c> property, text for a
        /// <c>#text</c> property, one element for each item of an array, and no element for a <see langword="null"/> property.
        /// </summary>
        /// <param name="name">The name of the element. A JSON value has no name of its own.</param>
        /// <param name="json">The JSON value.</param>
        /// <returns>The element.</returns>
        private static XmlElementNode ToXml(string name, JsonNode json)
        {
            var element = new XmlElementNode(name);
            if (json is JsonObject properties)
            {
                foreach (KeyValuePair<string, JsonNode?> property in properties)
                {
                    if (property.Value is not JsonNode value)
                    {
                        continue;
                    }

                    if (property.Key.StartsWith('@'))
                    {
                        element.SetAttribute(property.Key[1..], Text(value));
                    }
                    else if (property.Key == "#text")
                    {
                        element.Add(new XmlTextNode(Text(value)));
                    }
                    else if (value is JsonArray items)
                    {
                        // XML has no array. Each item is an element with the name of the property, and a null item is left out.
                        foreach (JsonNode item in items.OfType<JsonNode>())
                        {
                            element.Add(ToXml(property.Key, item));
                        }
                    }
                    else
                    {
                        element.Add(ToXml(property.Key, value));
                    }
                }
            }
            else
            {
                element.Add(new XmlTextNode(Text(json)));
            }

            return element;
        }

        #endregion

    }

}
