using System.Collections.Generic;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Shapes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 18: reads and writes text mixed with elements, CDATA, and content no member maps.
    /// </summary>
    public static class MixedContent
    {

        #region Public Methods

        /// <summary>
        /// Reads a help topic whose text holds elements, renders it as plain text, and adds a note to it.
        /// </summary>
        /// <param name="path">The path of a help topic, such as <c>artifacts/help/save-your-work.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil paragraph.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Paragraph topic = XmlSerializer.Deserialize<Paragraph>(file)
                ?? throw new InvalidDataException("The file holds a nil paragraph.");

            foreach (XmlMixedContentItem item in topic.Content)
            {
                switch (item)
                {
                    case XmlMixedText text:
                        output.Write(text.Text);
                        break;
                    case XmlMixedElement { Element: { LocalName: "Key" } key }:
                        output.Write($"[{key.InnerText}]");
                        break;
                    case XmlMixedElement { Element: { } element }:
                        output.Write(element.InnerText);
                        break;
                }
            }

            output.WriteLine();

            var note = new XmlElementNode("Note") { InnerText = "Unsaved changes are kept for 24 hours." };
            topic.Content.Add(new XmlMixedText(" "));
            topic.Content.Add(new XmlMixedElement(note));

            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(topic, options));
        }

        /// <summary>
        /// Reads an editor's settings file, keeps the attributes and elements no member maps, changes one setting, and saves the file with everything it had.
        /// </summary>
        /// <param name="path">The path of a settings file to change, such as a copy of <c>artifacts/config/editor-settings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds nil settings.</exception>
        public static void KeepUnmappedContent(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };

            Settings settings;
            using (FileStream file = File.OpenRead(path))
            {
                settings = XmlSerializer.Deserialize<Settings>(file, options)
                    ?? throw new InvalidDataException("The file holds nil settings.");
            }

            output.WriteLine($"Theme: {settings.Theme}");
            foreach (KeyValuePair<XmlName, string> attribute in settings.Extra?.Attributes ?? [])
            {
                output.WriteLine($"Kept attribute: {attribute.Key} = {attribute.Value}");
            }

            foreach (XmlElementNode element in settings.Extra?.Elements ?? [])
            {
                output.WriteLine($"Kept element: {element.LocalName}");
            }

            settings.Theme = "Light";
            using (FileStream file = File.Create(path))
            {
                XmlSerializer.Serialize(file, settings, options);
            }
        }

        /// <summary>
        /// Serializes a <see cref="Script"/> whose code is written as a CDATA section.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void WriteCData(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var script = new Script { Language = "js", Code = "if (a < b && b > 0) { run(); }" };

            output.WriteLine(XmlSerializer.Serialize(script, options));
        }

        #endregion

    }

}
