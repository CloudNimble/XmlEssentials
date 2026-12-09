using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Advanced
{

    /// <summary>
    /// The warehouses of a logistics network, in the shape of <c>artifacts/shipping/warehouses.xml</c>.
    /// </summary>
    [XmlRoot("Warehouses")]
    public sealed class WarehouseDirectory
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the warehouses, written as repeated <c>Warehouse</c> elements.
        /// </summary>
        [XmlElement("Warehouse")]
        public List<Warehouse> Warehouses { get; set; } = [];

        #endregion

    }

}
