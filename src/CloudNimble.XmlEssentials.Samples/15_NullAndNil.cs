using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Shapes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 15: writes and reads <see langword="null"/> values.
    /// </summary>
    public static class NullAndNil
    {

        #region Public Methods

        /// <summary>
        /// Serializes null members with the default handling, which marks each one with <c>xsi:nil</c>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };
            var contact = new Contact { Name = "Ada", Nickname = null, Age = null };

            string xml = XmlSerializer.Serialize(contact, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes an enumeration member as its name and as its number.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void EnumValues(TextWriter output)
        {
            var ticket = new Ticket { Id = 311, Priority = TicketPriority.High };

            var byName = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(ticket, byName));

            var byNumber = new XmlSerializerOptions { OmitXmlDeclaration = true, EnumHandling = XmlEnumHandling.Integer };
            output.WriteLine(XmlSerializer.Serialize(ticket, byNumber));
        }

        /// <summary>
        /// Leaves null members out of the document with <see cref="XmlIgnoreCondition.WhenWritingNull"/>.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void OmitNulls(TextWriter output)
        {
            var options = new XmlSerializerOptions
            {
                DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
                WriteIndented = true,
                NewLine = "\n",
            };

            var contact = new Contact { Name = "Ada", Nickname = null, Age = null };
            output.WriteLine(XmlSerializer.Serialize(contact, options));
        }

        /// <summary>
        /// Reads a CRM export whose contacts give a member each of the shapes a document can: present, left out, empty, and nil.
        /// </summary>
        /// <param name="path">The path of the export, such as <c>artifacts/crm/contacts.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadShapes(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                ContactList export = XmlSerializer.Deserialize<ContactList>(file)
                    ?? throw new XmlException("The contact list is nil.");

                foreach (Contact contact in export.Contacts)
                {
                    output.WriteLine($"{contact.Name}: nickname {Describe(contact.Nickname)}, age {contact.Age?.ToString() ?? "unknown"}");
                }
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Serializes a null reference as the document root.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void WriteNullRoot(TextWriter output)
        {
            Contact? nobody = null;

            string xml = XmlSerializer.Serialize(nobody);
            output.WriteLine(xml);
            output.WriteLine(XmlSerializer.Deserialize<Contact>(xml) is null);

            // An ignore condition is about members. The document still needs its root, so a null root is written.
            var omitNulls = new XmlSerializerOptions { DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull };
            output.WriteLine(XmlSerializer.Serialize(nobody, omitNulls) == xml);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Describes a string so that <see langword="null"/> and the empty string can be told apart in the output.
        /// </summary>
        /// <param name="value">The string to describe.</param>
        /// <returns><c>null</c>, <c>empty string</c>, or the string in quotation marks.</returns>
        private static string Describe(string? value)
        {
            return value switch
            {
                null => "null",
                "" => "empty string",
                _ => $"\"{value}\"",
            };
        }

        #endregion

    }

}
