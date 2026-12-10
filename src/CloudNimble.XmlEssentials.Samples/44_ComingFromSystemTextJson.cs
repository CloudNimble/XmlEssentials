using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Migration;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 44: what a developer who knows <c>System.Text.Json</c> meets first in XML.
    /// </summary>
    public static class ComingFromSystemTextJson
    {

        #region Fields

        /// <summary>
        /// The options of the catalog API, set the way <c>JsonSerializerOptions</c> is set, created once and reused.
        /// </summary>
        private static readonly XmlSerializerOptions s_api = new()
        {
            DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
            NewLine = "\n",
            PropertyNamingPolicy = XmlNamingPolicy.CamelCase,
            WriteIndented = true,
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Changes the price of a catalog item stored in the API's camel-case format.
        /// </summary>
        /// <param name="path">The path of the item, such as a copy of <c>artifacts/catalog/catalog-item-7.xml</c>.</param>
        /// <param name="price">The new price.</param>
        /// <exception cref="InvalidDataException">The file holds a nil item.</exception>
        public static void Run(string path, decimal price)
        {
            CatalogItem item = XmlSerializer.Deserialize<CatalogItem>(File.ReadAllBytes(path), s_api)
                ?? throw new InvalidDataException("The file holds a nil item.");

            item.UnitPrice = price;

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, item, s_api);
        }

        /// <summary>
        /// Reads a catalog item with no class, from a document, where the type of each value comes from the method that reads it.
        /// </summary>
        /// <param name="path">The path of the item, such as <c>artifacts/catalog/catalog-item-7.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void CheckStock(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            using XmlDocument document = XmlDocument.Parse(file);
            XmlElement unitPrice = document.RootElement.GetChild("unitPrice");
            XmlElement inStock = document.RootElement.GetChild("inStock");

            output.WriteLine($"unitPrice holds the text '{unitPrice.GetString()}', and GetDecimal reads {unitPrice.GetDecimal()}");
            output.WriteLine($"inStock holds the text '{inStock.GetString()}', and GetBoolean reads {inStock.GetBoolean()}");
            output.WriteLine($"Ten cost {unitPrice.GetDecimal() * 10}");
        }

        /// <summary>
        /// Reads a draft item whose description is nil and whose display name is empty, which XML tells apart.
        /// </summary>
        /// <param name="path">The path of the item, such as <c>artifacts/catalog/catalog-item-draft.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil item.</exception>
        public static void ReadDraft(string path, TextWriter output)
        {
            CatalogItem item = XmlSerializer.Deserialize<CatalogItem>(File.ReadAllBytes(path), s_api)
                ?? throw new InvalidDataException("The file holds a nil item.");

            output.WriteLine($"Item {item.Id}");
            output.WriteLine($"Description is null: {item.Description is null}");
            output.WriteLine($"DisplayName is empty: {item.DisplayName == ""}");
        }

        /// <summary>
        /// Writes an <see cref="Article"/> whose attributes choose a root name, a namespace, an XML attribute, element text, and
        /// a wrapped list.
        /// </summary>
        /// <param name="path">The path of the file to write.</param>
        public static void WriteArticle(string path)
        {
            var article = new Article
            {
                Id = 12,
                Title = "Reading XML as UTF-8",
                Author = new ArticleAuthor { Email = "ada@contoso.com", Name = "Ada" },
                Tags = ["xml", "dotnet"],
            };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, article, new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" });
        }

        #endregion

    }

}
