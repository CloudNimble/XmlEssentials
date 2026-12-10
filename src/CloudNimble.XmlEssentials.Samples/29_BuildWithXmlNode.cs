using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Nodes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 29: builds a document from nothing with the mutable <see cref="XmlNode"/> tree and writes it to a file.
    /// </summary>
    public static class BuildWithXmlNode
    {

        #region Public Methods

        /// <summary>
        /// Builds the <c>sitemap.xml</c> of a web site, with a link to the French version of the pages that have one.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void Run(string path)
        {
            const string sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
            string xhtml = KnownNamespaces.Sitemap["xhtml"];
            (string Url, DateOnly Modified, string? French)[] pages =
            [
                ("https://inventory.contoso.example/", new DateOnly(2026, 3, 16), "https://inventory.contoso.example/fr/"),
                ("https://inventory.contoso.example/pricing", new DateOnly(2026, 2, 2), "https://inventory.contoso.example/fr/tarifs"),
                ("https://inventory.contoso.example/releases", new DateOnly(2026, 3, 16), null),
            ];

            var urlset = new XmlElementNode("urlset", sitemap);
            urlset.Attributes.Add(new XmlAttributeNode("xhtml", xhtml, XmlNamespaces.Xmlns, "xmlns"));

            foreach ((string url, DateOnly modified, string? french) in pages)
            {
                XmlElementNode page = urlset.AddElement("url", sitemap);
                page.AddElement("loc", sitemap).InnerText = url;
                page.AddElement("lastmod", sitemap).InnerText = modified.ToString("yyyy-MM-dd");

                if (french is not null)
                {
                    var alternate = new XmlElementNode("link", xhtml, "xhtml");
                    alternate.SetAttribute("rel", "alternate");
                    alternate.SetAttribute("hreflang", "fr");
                    alternate.SetAttribute("href", french);
                    page.Add(alternate);
                }
            }

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });
            urlset.WriteTo(writer);
        }

        #endregion

    }

}
