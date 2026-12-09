using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Schemas;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 36: reads and writes documents of a partner schema with the classes and the context that the generator creates
    /// from <c>Schemas\catalog.xsd</c>. Generating types from a schema is a preview feature.
    /// </summary>
    public static class GenerateTypesFromXsd
    {

        #region Public Methods

        /// <summary>
        /// Reads a supplier's catalog with the generated context and lists what can be ordered.
        /// </summary>
        /// <param name="path">The path of a catalog that follows the schema, such as <c>artifacts/catalog/supplier-catalog.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil catalog.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Catalog catalog = XmlSerializer.Deserialize(file, CatalogXmlContext.Default.Catalog)
                ?? throw new InvalidDataException("The file holds a nil catalog.");

            output.WriteLine($"Catalog of {catalog.published:yyyy-MM-dd}");
            foreach (Catalog_Product product in catalog.Product)
            {
                if (product.Availability is Availability.Discontinued)
                {
                    continue;
                }

                string weight = product.Weight is double kilograms ? $"{kilograms} kg" : "weight unknown";
                output.WriteLine($"  {product.sku} {product.Name}: {product.Price}, {product.Availability}, {weight}, from {product.Supplier.Name}");
            }
        }

        /// <summary>
        /// Writes a catalog in the partner schema with the generated <c>Default</c> context, whose options carry the
        /// schema's target namespace.
        /// </summary>
        /// <param name="path">The path of the catalog file to write.</param>
        public static void WriteCatalog(string path)
        {
            var catalog = new Catalog
            {
                published = new DateOnly(2026, 3, 15),
                Product =
                [
                    new Catalog_Product
                    {
                        sku = "WC-080",
                        Name = "1080p webcam",
                        Price = 59.95m,
                        Availability = Availability.InStock,
                        Weight = 0.16,
                        Supplier = new Supplier { Name = "Contoso Peripherals", Country = "US" },
                    },
                    new Catalog_Product
                    {
                        sku = "CB-012",
                        Name = "USB-C cable, 1 m",
                        Price = 12.50m,
                        Availability = Availability.BackOrder,
                        Weight = null,
                        Supplier = new Supplier { Name = "Litware Hardware", Country = "TW" },
                    },
                ],
            };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, catalog, CatalogXmlContext.Default.Catalog);
        }

        #endregion

    }

}
