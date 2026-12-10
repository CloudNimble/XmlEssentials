using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Orders;
using InvoiceCustomer = CloudNimble.XmlEssentials.Samples.Models.Serialization.InvoiceCustomer;
using InvoiceLine = CloudNimble.XmlEssentials.Samples.Models.Serialization.InvoiceLine;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 13: creates, reuses, copies, and freezes <see cref="XmlSerializerOptions"/>.
    /// </summary>
    public static class ConfigureOptions
    {

        #region Fields

        private static readonly XmlSerializerOptions s_compact = new()
        {
            OmitXmlDeclaration = true,
            PropertyNamingPolicy = XmlNamingPolicy.CamelCase,
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Serializes two objects with one options instance that is created once and reused.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(TextWriter output)
        {
            output.WriteLine(XmlSerializer.Serialize(new InvoiceLine { Sku = "KB-101", Quantity = 2 }, s_compact));
            output.WriteLine(XmlSerializer.Serialize(new InvoiceCustomer { Name = "Contoso", Email = "ap@contoso.example" }, s_compact));
        }

        /// <summary>
        /// Serializes one object with each built-in options instance.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void BuiltInInstances(TextWriter output)
        {
            var line = new InvoiceLine { Sku = "KB-101", Quantity = 2 };

            output.WriteLine(XmlSerializer.Serialize(line, XmlSerializerOptions.Default));
            output.WriteLine(XmlSerializer.Serialize(line, XmlSerializerOptions.Web));
            output.WriteLine(XmlSerializer.Serialize(line, XmlSerializerOptions.Strict));
        }

        /// <summary>
        /// Reads a purchase order under the strict defaults, which turn a duplicate element, a comment, or an unknown member into an error.
        /// </summary>
        /// <param name="path">The path of a purchase order, such as <c>artifacts/orders/purchase-order-duplicate-customer.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void StrictDefaults(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                XmlSerializer.Deserialize<PurchaseOrder>(file, XmlSerializerOptions.Strict);
                output.WriteLine($"Accepted {Path.GetFileName(path)}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Starts from a set of defaults, and copies an existing instance to change one setting.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void CopyAndChange(TextWriter output)
        {
            var web = new XmlSerializerOptions(XmlSerializerDefaults.Web)
            {
                WriteIndented = true,
                NewLine = "\n",
            };

            var line = new InvoiceLine { Sku = "KB-101", Quantity = 2 };
            output.WriteLine(XmlSerializer.Serialize(line, web));

            var flat = new XmlSerializerOptions(web) { WriteIndented = false };
            output.WriteLine($"Source is read-only: {web.IsReadOnly}. Copy is read-only: {flat.IsReadOnly}.");
            output.WriteLine(XmlSerializer.Serialize(line, flat));
        }

        /// <summary>
        /// Shows when an options instance becomes read-only: at its first use, or when <see cref="XmlSerializerOptions.MakeReadOnly"/>
        /// is called.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadOnly(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine($"Before first use: {options.IsReadOnly}");

            XmlSerializer.Serialize(new InvoiceLine { Sku = "KB-101", Quantity = 2 }, options);
            output.WriteLine($"After first use: {options.IsReadOnly}");

            var frozen = new XmlSerializerOptions();
            frozen.MakeReadOnly();
            output.WriteLine($"After MakeReadOnly: {frozen.IsReadOnly}");
        }

        /// <summary>
        /// Changes a setting of an options instance after its first use, which throws.
        /// </summary>
        /// <exception cref="InvalidOperationException">Always: the instance became read-only when it serialized.</exception>
        public static void ChangeAfterFirstUse()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            XmlSerializer.Serialize(new InvoiceLine { Sku = "KB-101", Quantity = 2 }, options);

            options.WriteIndented = true;
        }

        #endregion

    }

}
