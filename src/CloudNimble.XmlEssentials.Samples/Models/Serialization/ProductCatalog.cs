using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Serialization
{

    /// <summary>
    /// A supplier's product feed, in the shape of <c>artifacts/catalog/products.xml</c>.
    /// </summary>
    [XmlRoot("catalog")]
    public sealed class ProductCatalog
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the products, written as repeated <c>product</c> elements.
        /// </summary>
        [XmlElement("product")]
        public List<CatalogItem> Products { get; set; } = [];

        #endregion

    }

}
