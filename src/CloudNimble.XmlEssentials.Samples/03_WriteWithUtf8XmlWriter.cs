using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 3: writes a UTF-8 file with <see cref="Utf8XmlWriter"/>.
    /// </summary>
    public static class WriteWithUtf8XmlWriter
    {

        #region Public Methods

        /// <summary>
        /// Writes the warehouse pick list for an order straight to a file, with attributes, numbers, and text that needs escaping.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void Run(string path)
        {
            (string Sku, string Bin, int Quantity)[] picks = [("MN-270", "A-04-2", 2), ("DK-310", "B-11-1", 2), ("CB-005", "C-02-5", 6)];

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("PickList");
            writer.WriteAttributeNumber("order", 1042);
            foreach ((string sku, string bin, int quantity) in picks)
            {
                writer.WriteStartElement("Pick");
                writer.WriteAttributeString("sku", sku);
                writer.WriteAttributeString("bin", bin);
                writer.WriteAttributeNumber("quantity", quantity);
                writer.WriteEndElement();
            }

            writer.WriteElementString("Note", "Monitors & docks ship in separate boxes");
            writer.WriteEndElement();
        }

        #endregion

    }

}
