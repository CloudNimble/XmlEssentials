using System.Collections.Generic;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Shapes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 14: puts serialized elements and attributes in XML namespaces.
    /// </summary>
    public static class Namespaces
    {

        #region Public Methods

        /// <summary>
        /// Puts a whole document in one namespace with <see cref="XmlSerializerOptions.DefaultNamespace"/>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(TextWriter output)
        {
            var options = new XmlSerializerOptions
            {
                DefaultNamespace = "urn:example:shipping",
                WriteIndented = true,
                NewLine = "\n",
            };

            var shipment = new Shipment { Id = 1042, Carrier = "Contoso Freight" };
            string xml = XmlSerializer.Serialize(shipment, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Chooses the prefixes of a document with <see cref="XmlSerializerOptions.Namespaces"/>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ChoosePrefixes(TextWriter output)
        {
            var options = new XmlSerializerOptions
            {
                Namespaces = new Dictionary<string, string>
                {
                    [""] = "urn:example:billing",
                    ["audit"] = "urn:example:audit",
                    ["ship"] = "urn:example:shipping",
                },
                WriteIndented = true,
                NewLine = "\n",
            };

            var invoice = new Invoice
            {
                Number = 7,
                Revision = 2,
                Customer = "Fabrikam",
                Note = "Leave at the front desk",
            };

            output.WriteLine(XmlSerializer.Serialize(invoice, options));
        }

        /// <summary>
        /// Compares qualified names, and finds the elements of a file that are marked <c>xsi:nil</c> by the attribute's well-known name and namespace.
        /// </summary>
        /// <param name="path">The path of the file to search, such as <c>artifacts/registrations/nil-plan.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void CompareNames(string path, TextWriter output)
        {
            var written = new XmlName("Invoice", "urn:example:billing", "b");
            var expected = new XmlName("Invoice", "urn:example:billing");
            var unqualified = new XmlName("Invoice");

            output.WriteLine(written);
            output.WriteLine(expected);
            output.WriteLine(unqualified);
            output.WriteLine(written == expected);
            output.WriteLine(written == unqualified);

            int nil = 0;
            var reader = new Utf8XmlReader(File.ReadAllBytes(path));
            while (reader.Read())
            {
                while (reader.MoveToNextAttribute())
                {
                    if (reader.LocalNameEquals(XmlAttributes.Nil) && reader.NamespaceUriEquals(XmlNamespaces.Xsi))
                    {
                        nil++;
                    }
                }
            }

            output.WriteLine($"{nil} element marked xsi:nil");
        }

        /// <summary>
        /// Serializes a type whose root, one element, and one attribute each name a namespace.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void QualifyMembers(TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };
            var invoice = new Invoice
            {
                Number = 7,
                Revision = 2,
                Customer = "Fabrikam",
                Note = "Leave at the front desk",
            };

            output.WriteLine(XmlSerializer.Serialize(invoice, options));
        }

        /// <summary>
        /// Serializes a type in a namespace with one element that is in no namespace.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void PutMemberInNoNamespace(TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };
            var order = new LegacyOrder { Customer = "Fabrikam", Id = 7 };

            output.WriteLine(XmlSerializer.Serialize(order, options));
        }

        /// <summary>
        /// Reads an invoice whose sender chose prefixes of its own, and rejects one whose root element is in another namespace.
        /// </summary>
        /// <param name="path">The path of an invoice, such as <c>artifacts/billing/invoice-7.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadPrefixes(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                Invoice invoice = XmlSerializer.Deserialize<Invoice>(file)
                    ?? throw new XmlException("The invoice is nil.");

                output.WriteLine($"Invoice {invoice.Number}, revision {invoice.Revision}, for {invoice.Customer}: {invoice.Note}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Declares a prefix on the type with <c>[XmlNamespaceDeclaration]</c>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DeclareOnType(TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n", OmitXmlDeclaration = true };
            var show = new PodcastShow { Title = "Field Notes", Author = "Contoso Radio" };

            output.WriteLine(XmlSerializer.Serialize(show, options));
        }

        /// <summary>
        /// Takes the prefixes of an existing file with <see cref="XmlDocument.DiscoverNamespaces(Stream, XmlDocumentOptions)"/>, so a new document uses the same ones.
        /// </summary>
        /// <param name="path">The path of an existing invoice, such as <c>artifacts/billing/invoice-6.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DiscoverPrefixes(string path, TextWriter output)
        {
            using FileStream existing = File.OpenRead(path);
            var namespaces = XmlDocument.DiscoverNamespaces(existing);
            foreach (var (prefix, namespaceUri) in namespaces)
            {
                output.WriteLine($"'{prefix}' is {namespaceUri}");
            }

            var options = new XmlSerializerOptions { Namespaces = namespaces, WriteIndented = true, NewLine = "\n", OmitXmlDeclaration = true };
            var invoice = new Invoice { Number = 7, Revision = 2, Customer = "Fabrikam", Note = "Leave at the front desk" };
            output.WriteLine(XmlSerializer.Serialize(invoice, options));
        }

        /// <summary>
        /// Declares the customary prefixes of a format with <see cref="KnownNamespaces"/>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void UseKnownNamespaces(TextWriter output)
        {
            var options = new XmlSerializerOptions { Namespaces = KnownNamespaces.Podcast, WriteIndented = true, NewLine = "\n", OmitXmlDeclaration = true };
            var show = new PodcastShow { Title = "Field Notes", Author = "Contoso Radio" };

            output.WriteLine(XmlSerializer.Serialize(show, options));
        }

        #endregion

    }

}
