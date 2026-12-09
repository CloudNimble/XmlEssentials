using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 27: finds elements and attributes in a parsed document, reads them as .NET values, and reads text with and
    /// without its markup, with <see cref="XmlElement"/>.
    /// </summary>
    public static class QueryWithXmlElement
    {

        #region Public Methods

        /// <summary>
        /// Lists the products in a supplier catalog that cost less than a limit.
        /// </summary>
        /// <param name="path">The path of a supplier catalog, such as <c>artifacts/catalog/products.xml</c>.</param>
        /// <param name="limit">The highest price to list.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, decimal limit, TextWriter output)
        {
            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(path));
            XmlElement catalog = document.RootElement;

            output.WriteLine($"{catalog.GetAttribute("supplier").GetString()}, under {limit}:");
            foreach (XmlElement product in catalog.EnumerateChildren())
            {
                if (product.ValueKind is XmlValueKind.Element && product.GetChild("unit-price").GetDecimal() < limit)
                {
                    output.WriteLine($"  {product.GetAttribute("sku").GetString()} {product.GetChild("title").GetString()}");
                }
            }
        }

        /// <summary>
        /// Reads an editor's settings file, where some settings are in a namespace of their own and some are optional.
        /// </summary>
        /// <param name="path">The path of a settings file, such as <c>artifacts/config/editor-settings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadSettings(string path, TextWriter output)
        {
            const string ui = "urn:example:ui";

            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(path));
            XmlElement settings = document.RootElement;

            output.WriteLine($"Theme: {settings.GetChild("Theme").GetString()}");

            if (settings.TryGetChild("Font", ui, out XmlElement font))
            {
                output.WriteLine($"Font: {font.GetString()}, {font.GetAttribute("size").GetInt32()} pt");
            }

            output.WriteLine(settings.TryGetAttribute("density", out XmlElement density)
                ? $"Density: {density.GetString()}"
                : "Density: normal");
        }

        /// <summary>
        /// Checks the quantity of every line of a purchase order before the order is accepted, and names the lines that are
        /// not whole numbers.
        /// </summary>
        /// <param name="path">The path of a purchase order file, such as <c>artifacts/orders/purchase-order-bad-quantity.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void CheckQuantities(string path, TextWriter output)
        {
            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(path));
            int problems = 0;

            foreach (XmlElement line in document.RootElement.EnumerateChildren())
            {
                if (line.LocalName != "Line")
                {
                    continue;
                }

                XmlElement quantity = line.GetChild("Quantity");
                if (!quantity.TryGetInt32(out int _))
                {
                    problems++;
                    output.WriteLine($"{line.GetChild("Sku").GetString()}: '{quantity.GetString()}' is not a quantity");
                }
            }

            output.WriteLine(problems == 0 ? "Every quantity is a number" : $"{problems} line(s) to fix");
        }

        /// <summary>
        /// Reads a help article as plain text for a search index and as markup for display.
        /// </summary>
        /// <param name="path">The path of a help article, such as <c>artifacts/help/save-your-work.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void IndexArticle(string path, TextWriter output)
        {
            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(path));
            XmlElement paragraph = document.RootElement;

            output.WriteLine($"Search text: {paragraph.GetInnerText()}");
            output.WriteLine($"Markup: {paragraph.GetRawXml()}");
        }

        #endregion

    }

}
