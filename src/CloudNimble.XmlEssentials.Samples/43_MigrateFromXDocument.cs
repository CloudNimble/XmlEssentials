using System.Collections.Generic;
using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 43: the <see cref="XmlDocument"/> and <see cref="XmlNode"/> code that replaces LINQ to XML and
    /// <c>System.Xml.XmlDocument</c> code, on a <c>web.config</c> file.
    /// </summary>
    public static class MigrateFromXDocument
    {

        #region Public Methods

        /// <summary>
        /// Reads the settings and the connection strings of a configuration file with the read-only <see cref="XmlDocument"/>.
        /// </summary>
        /// <param name="path">The path of the configuration file, such as <c>artifacts/config/web.config</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            var elementsOnly = new XmlDocumentOptions
            {
                CommentHandling = XmlCommentHandling.Skip,
                WhitespaceHandling = XmlWhitespaceHandling.Insignificant,
            };

            using FileStream file = File.OpenRead(path);
            using XmlDocument document = XmlDocument.Parse(file, elementsOnly);
            XmlElement configuration = document.RootElement;

            foreach (XmlElement setting in configuration.GetChild("appSettings").EnumerateChildren())
            {
                if (setting.LocalName is "add")
                {
                    output.WriteLine($"{setting.GetAttribute("key").GetString()} = {setting.GetAttribute("value").GetString()}");
                }
            }

            foreach (XmlElement connection in configuration.GetChild("connectionStrings").EnumerateChildren())
            {
                output.WriteLine($"Connection string: {connection.GetAttribute("name").GetString()}");
            }
        }

        /// <summary>
        /// Finds every element, at any depth, that names a target framework, which LINQ to XML does with <c>Descendants</c>.
        /// </summary>
        /// <param name="path">The path of the configuration file, such as <c>artifacts/config/web.config</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void FindTargetFrameworks(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            using XmlDocument document = XmlDocument.Parse(file);

            var pending = new Queue<XmlElement>([document.RootElement]);
            while (pending.TryDequeue(out XmlElement element))
            {
                if (element.TryGetAttribute("targetFramework", out XmlElement framework))
                {
                    output.WriteLine($"<{element.LocalName}> targets {framework.GetString()}");
                }

                foreach (XmlElement child in element.EnumerateChildren())
                {
                    pending.Enqueue(child);
                }
            }
        }

        /// <summary>
        /// Prepares a configuration file for production with the mutable <see cref="XmlNode"/> tree: turns off debug
        /// compilation, raises the page size, and saves the file in the layout it had.
        /// </summary>
        /// <param name="path">The path of the configuration file, such as a copy of <c>artifacts/config/web.config</c>.</param>
        public static void PrepareForProduction(string path)
        {
            var configuration = (XmlElementNode)XmlNode.Parse(File.ReadAllText(path));

            configuration["system.web"]!["compilation"]!.SetAttribute("debug", "false");
            configuration["appSettings"]!.OfType<XmlElementNode>().First(add => add.Attributes["key"]?.Value == "PageSize").SetAttribute("value", "50");

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions
            {
                EmptyElementStyle = XmlEmptyElementStyle.SelfClosingWithSpace,
                NewLine = "\n",
                OmitXmlDeclaration = true,
            });
            configuration.WriteTo(writer);
        }

        #endregion

    }

}
