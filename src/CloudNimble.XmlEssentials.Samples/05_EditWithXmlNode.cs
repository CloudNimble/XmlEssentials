using System.IO;
using CloudNimble.Text.Xml.Nodes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 5: changes a file in memory with the mutable <see cref="XmlNode"/> tree and saves it.
    /// </summary>
    public static class EditWithXmlNode
    {

        #region Public Methods

        /// <summary>
        /// Approves a purchase order: sets two attributes on its root element and saves the file.
        /// </summary>
        /// <param name="path">The path of a purchase order file to change, such as a copy of <c>artifacts/orders/purchase-order.xml</c>.</param>
        public static void Run(string path)
        {
            var order = (XmlElementNode)XmlNode.Parse(File.ReadAllText(path));

            order.SetAttribute("status", "approved");
            order.SetAttribute("approvedBy", "j.alvarez");

            File.WriteAllText(path, order.ToString());
        }

        #endregion

    }

}
