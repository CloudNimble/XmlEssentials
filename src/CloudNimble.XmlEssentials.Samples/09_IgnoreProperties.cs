using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Serialization;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 9: leaves properties and fields out of the XML that <see cref="XmlSerializer"/> writes and reads.
    /// </summary>
    public static class IgnoreProperties
    {

        #region Public Methods

        /// <summary>
        /// Reads a posted sign-up form into a <see cref="UserAccount"/>, whose password is never taken from XML, and writes an account without its password.
        /// </summary>
        /// <param name="path">The path of a posted form, such as <c>artifacts/accounts/signup.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil account.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            UserAccount signup = XmlSerializer.Deserialize<UserAccount>(file)
                ?? throw new InvalidDataException("The file holds a nil account.");

            output.WriteLine($"{signup.UserName} <{signup.Email}>, password read: {signup.Password is not null}");

            signup.Password = "a hash the server computed";
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(signup, options));
        }

        /// <summary>
        /// Serializes a <see cref="UserProfile"/>, whose members are ignored one by one when they are null or default.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Conditions(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            var empty = new UserProfile { DisplayName = "Ada" };
            output.WriteLine(XmlSerializer.Serialize(empty, options));

            var full = new UserProfile { DisplayName = "Ada", Bio = "Mathematician", SignInCount = 3, Website = "https://contoso.example" };
            output.WriteLine(XmlSerializer.Serialize(full, options));
        }

        /// <summary>
        /// Serializes a <see cref="PurchaseOrder"/> with each ignore condition set for every member at once.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DefaultCondition(TextWriter output)
        {
            var order = new PurchaseOrder { Id = 1042 };

            var never = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(order, never));

            var whenNull = new XmlSerializerOptions
            {
                OmitXmlDeclaration = true,
                DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
            };
            output.WriteLine(XmlSerializer.Serialize(order, whenNull));

            var whenDefault = new XmlSerializerOptions
            {
                OmitXmlDeclaration = true,
                DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingDefault,
            };
            output.WriteLine(XmlSerializer.Serialize(order, whenDefault));
        }

        /// <summary>
        /// Serializes a <see cref="Rectangle"/> with and without its read-only property.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ReadOnlyProperties(TextWriter output)
        {
            var rectangle = new Rectangle { Width = 4, Height = 3 };

            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(rectangle, options));

            var skipReadOnly = new XmlSerializerOptions { OmitXmlDeclaration = true, IgnoreReadOnlyProperties = true };
            output.WriteLine(XmlSerializer.Serialize(rectangle, skipReadOnly));
        }

        /// <summary>
        /// Serializes a <see cref="Coordinates"/>, whose data is in public fields.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Fields(TextWriter output)
        {
            var position = new Coordinates { Latitude = 47.5, Longitude = -122.25 };

            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            output.WriteLine(XmlSerializer.Serialize(position, options));

            var withFields = new XmlSerializerOptions { OmitXmlDeclaration = true, IncludeFields = true };
            output.WriteLine(XmlSerializer.Serialize(position, withFields));

            var writableFields = new XmlSerializerOptions { OmitXmlDeclaration = true, IncludeFields = true, IgnoreReadOnlyFields = true };
            output.WriteLine(XmlSerializer.Serialize(position, writableFields));
        }

        #endregion

    }

}
