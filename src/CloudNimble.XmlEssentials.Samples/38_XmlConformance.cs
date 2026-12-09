using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 38: reads a file written on Windows and gets the values XML defines, and writes values that a reader gives
    /// back unchanged.
    /// </summary>
    public static class XmlConformance
    {

        #region Public Methods

        /// <summary>
        /// Reads a help desk ticket whose lines end with CR LF, whose subject attribute holds a tab and a line break, and whose
        /// body holds entity and character references.
        /// </summary>
        /// <param name="path">The path of the ticket, such as <c>artifacts/support/ticket-4471.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            using XmlDocument document = XmlDocument.Parse(file);
            XmlElement ticket = document.RootElement;

            output.WriteLine($"Ticket {ticket.GetAttribute("id").GetInt32()} from {ticket.GetChild("Customer").GetString()}");
            output.WriteLine($"Subject: [{ticket.GetAttribute("subject").GetString()}]");
            output.WriteLine(ticket.GetChild("Body").GetString());
        }

        /// <summary>
        /// Writes a ticket whose subject and body are text a user typed.
        /// </summary>
        /// <param name="path">The path of the ticket file to write.</param>
        /// <param name="subject">The subject, written as an attribute.</param>
        /// <param name="body">The body, written as the text of an element.</param>
        public static void WriteTicket(string path, string subject, string body)
        {
            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { NewLine = "\n" });

            writer.WriteStartElement("Ticket");
            writer.WriteAttributeString("subject", subject);
            writer.WriteElementString("Body", body);
            writer.WriteEndElement();
        }

        #endregion

    }

}
