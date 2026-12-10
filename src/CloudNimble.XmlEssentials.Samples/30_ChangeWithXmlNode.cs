using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 30: parses a file into the mutable <see cref="XmlNode"/> tree, changes it, and saves it in the layout it had.
    /// </summary>
    public static class ChangeWithXmlNode
    {

        #region Public Methods

        /// <summary>
        /// Sets the version of a package in a project file: changes the reference when the project has one, and adds one
        /// laid out like the others when it doesn't.
        /// </summary>
        /// <param name="path">The path of the project file, such as a copy of <c>artifacts/build/Contoso.Inventory.Api.csproj</c>.</param>
        /// <param name="package">The name of the package.</param>
        /// <param name="version">The version to reference.</param>
        public static void Run(string path, string package, string version)
        {
            var project = (XmlElementNode)XmlNode.Parse(File.ReadAllText(path));
            XmlElementNode packages = project.OfType<XmlElementNode>().First(group => group["PackageReference"] is not null);
            XmlElementNode? reference = packages.OfType<XmlElementNode>()
                .FirstOrDefault(item => item.Attributes["Include"]?.Value == package);

            if (reference is null)
            {
                // Copy the last reference, and the line break and indentation before it when the file has them, so that the new one looks like the rest.
                XmlNodeList items = packages.Children;
                int last = items.IndexOf(packages.OfType<XmlElementNode>().Last());
                reference = (XmlElementNode)items[last].DeepClone();
                reference.SetAttribute("Include", package);
                items.Insert(last + 1, reference);
                if (items.ElementAtOrDefault(last - 1) is XmlTextNode indentation)
                {
                    items.Insert(last + 1, indentation.DeepClone());
                }
            }

            reference.SetAttribute("Version", version);

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions
            {
                EmptyElementStyle = XmlEmptyElementStyle.SelfClosingWithSpace,
                NewLine = "\n",
                OmitXmlDeclaration = true,
            });
            project.WriteTo(writer);
        }

        /// <summary>
        /// Removes a package reference from a project file, with the line it was on.
        /// </summary>
        /// <param name="path">The path of the project file, such as a copy of <c>artifacts/build/Contoso.Inventory.Api.csproj</c>.</param>
        /// <param name="package">The name of the package.</param>
        public static void RemoveReference(string path, string package)
        {
            var project = (XmlElementNode)XmlNode.Parse(File.ReadAllText(path));

            foreach (XmlElementNode group in project.OfType<XmlElementNode>())
            {
                XmlElementNode? reference = group.OfType<XmlElementNode>()
                    .FirstOrDefault(item => item.Attributes["Include"]?.Value == package);

                if (reference is null)
                {
                    continue;
                }

                // Remove the line break and indentation that start the reference's line too, when the file has them.
                int index = group.Children.IndexOf(reference);
                group.Children.RemoveAt(index);
                if (group.Children.ElementAtOrDefault(index - 1) is XmlTextNode indentation)
                {
                    group.Children.Remove(indentation);
                }
            }

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions
            {
                EmptyElementStyle = XmlEmptyElementStyle.SelfClosingWithSpace,
                NewLine = "\n",
                OmitXmlDeclaration = true,
            });
            project.WriteTo(writer);
        }

        #endregion

    }

}
