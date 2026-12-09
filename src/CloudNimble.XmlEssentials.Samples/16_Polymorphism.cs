using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
#if NET11_0_OR_GREATER
using CloudNimble.XmlEssentials.Samples.Models.Closed;
#endif
using CloudNimble.XmlEssentials.Samples.Models.Shapes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 16: serializes the members of derived types.
    /// </summary>
    public static class Polymorphism
    {

        #region Public Methods

        /// <summary>
        /// Reads a catalog into a list of a base type, where the element name of each entry says which derived type it is.
        /// </summary>
        /// <param name="path">The path of a catalog, such as <c>artifacts/catalog/media-catalog.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil catalog.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Catalog catalog = XmlSerializer.Deserialize<Catalog>(file)
                ?? throw new InvalidDataException("The file holds a nil catalog.");

            foreach (Product product in catalog.Products)
            {
                string detail = product switch
                {
                    Book book => $"book by {book.Author}",
                    Dvd dvd => $"{dvd.Runtime}-minute DVD",
                    _ => "other product",
                };

                output.WriteLine($"{product.Title}: {detail}");
            }
        }

        /// <summary>
        /// Serializes a list whose items are of several unrelated types, each under the element name the member gives its type.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ChooseByElementName(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var timeline = new Timeline
            {
                Events = { "start", 5, new TimelineMark { Title = "half" }, "end" },
            };

            string xml = XmlSerializer.Serialize(timeline, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes a derived type as the document root, named by an <c>xsi:type</c> attribute, reads it back, and a type the base
        /// does not declare as its nearest declared ancestor.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void FallBackToAncestor(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            Vehicle truck = new Truck { Make = "Northwind", Payload = 12000 };
            output.WriteLine(XmlSerializer.Serialize(truck, options));

            Vehicle sportsCar = new SportsCar { Make = "Contoso", Doors = 2, TopSpeed = 310 };
            string xml = XmlSerializer.Serialize(sportsCar, options);
            output.WriteLine(xml);

            Vehicle? copy = XmlSerializer.Deserialize<Vehicle>(xml, options);
            output.WriteLine($"Read as a Car: {copy is Car}. Read as a SportsCar: {copy is SportsCar}.");
        }

        /// <summary>
        /// Serializes a non-public member that is marked with <c>[XmlInclude]</c>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void IncludeNonPublicMember(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var account = new Account { Name = "Operations", LedgerCode = "OPS-17" };

            output.WriteLine(XmlSerializer.Serialize(account, options));
        }

        /// <summary>
        /// Serializes a list whose elements have two names and one type, so each value names its element.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void NameEachValue(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var card = new ContactCard
            {
                Phones = { new XmlNamedValue("Work", "555-0100"), new XmlNamedValue("Home", "555-0199") },
            };

            string xml = XmlSerializer.Serialize(card, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes a runtime type that the base type does not declare, which is rejected by default.
        /// </summary>
        /// <exception cref="NotSupportedException">Always: <c>Ebook</c> is not a declared derived type of <c>Product</c>.</exception>
        public static void RejectUnknownType()
        {
            var catalog = new Catalog
            {
                Products = [new Ebook { Title = "Refactoring", Author = "Martin Fowler", Format = "EPUB" }],
            };

            XmlSerializer.Serialize(catalog);
        }

        /// <summary>
        /// Shows why the declared type matters: the same object serialized as its base type and as <see cref="object"/>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void SerializeDeclaredType(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            var card = new CardPayment { Amount = 59.90m, LastFour = "4242" };

            output.WriteLine(XmlSerializer.Serialize<Payment>(card, options));
            output.WriteLine(XmlSerializer.Serialize(card, options));
            output.WriteLine(XmlSerializer.Serialize(card, card.GetType(), options));
        }

#if NET11_0_OR_GREATER
        /// <summary>
        /// Takes the derived types of a closed type from the list the compiler makes, with no attributes.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void InferClosedTypes(TextWriter output)
        {
            var options = new XmlSerializerOptions
            {
                InferClosedTypePolymorphism = true,
                NewLine = "\n",
                OmitXmlDeclaration = true,
                WriteIndented = true,
            };
            var outbox = new Outbox
            {
                Messages =
                {
                    new EmailNotification { Text = "Your order shipped.", Address = "ada@example.com" },
                    new SmsNotification { Text = "Your code is 4242.", Number = "+1 555 0100" },
                },
            };

            string xml = XmlSerializer.Serialize(outbox, options);
            output.WriteLine(xml);
        }
#endif

        /// <summary>
        /// Reads a checkout whose payment names its derived type with a <c>kind</c> attribute, and rejects a kind the type doesn't declare.
        /// </summary>
        /// <param name="path">The path of a checkout, such as <c>artifacts/checkout/card.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void UseAttributeDiscriminator(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                Checkout checkout = XmlSerializer.Deserialize<Checkout>(file)
                    ?? throw new XmlException("The checkout is nil.");

                string paid = checkout.Payment switch
                {
                    CardPayment card => $"{card.Amount} by card ending {card.LastFour}",
                    BankTransfer transfer => $"{transfer.Amount} by bank transfer {transfer.Reference}",
                    _ => "nothing yet",
                };

                output.WriteLine($"Order {checkout.OrderId}: paid {paid}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        #endregion

    }

}
