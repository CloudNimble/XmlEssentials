using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Shapes
{

    /// <summary>
    /// A CRM export, in the shape of <c>artifacts/crm/contacts.xml</c>.
    /// </summary>
    [XmlRoot("Contacts")]
    public sealed class ContactList
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the contacts, written as repeated <c>Contact</c> elements.
        /// </summary>
        [XmlElement("Contact")]
        public List<Contact> Contacts { get; set; } = [];

        #endregion

    }

}
