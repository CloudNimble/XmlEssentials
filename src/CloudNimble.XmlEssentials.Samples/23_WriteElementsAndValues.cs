using System;
using System.Buffers;
using System.IO;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 23: writes files and response bodies with elements, attributes, and typed values, in the layout a reader
    /// expects, with <see cref="Utf8XmlWriter"/>.
    /// </summary>
    public static class WriteElementsAndValues
    {

        #region Public Methods

        /// <summary>
        /// Writes the shipping manifest for an order to a file.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void Run(string path)
        {
            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, new XmlWriterOptions { Indented = true, NewLine = "\n" });

            writer.WriteStartElement("Shipment");
            writer.WriteAttributeNumber("order", 1042);
            writer.WriteElementString("Id", new Guid("6f1c2e0a-8d3b-4a57-9e21-0c4b7d5f9a13"));
            writer.WriteElementString("Shipped", new DateTimeOffset(2026, 3, 16, 9, 42, 0, TimeSpan.Zero));
            writer.WriteElementString("Carrier", "Contoso Freight");
            writer.WriteElementNumber("Parcels", 3);
            writer.WriteElementNumber("WeightKg", 18.4);
            writer.WriteElementBoolean("Insured", true);
            writer.WriteElementString("Handling", "Monitors & docks: keep upright, <= 2 high");
            writer.WriteNilElement("SignedBy");
            writer.WriteEndElement();
        }

        /// <summary>
        /// Writes the status of an order to a response body that the host hands over as an <see cref="IBufferWriter{T}"/>,
        /// such as the <c>BodyWriter</c> of an ASP.NET Core response.
        /// </summary>
        /// <param name="body">The response body.</param>
        public static void WriteResponseBody(IBufferWriter<byte> body)
        {
            using var writer = new Utf8XmlWriter(body);

            writer.WriteStartElement("OrderStatus");
            writer.WriteElementNumber("OrderId", 1042);
            writer.WriteElementString("State", "Shipped");
            writer.WriteElementString("Shipped", new DateTimeOffset(2026, 3, 16, 9, 42, 0, TimeSpan.Zero));
            writer.WriteEndElement();
        }

        /// <summary>
        /// Writes a <c>Directory.Packages.props</c> file in the layout Visual Studio uses: no declaration, a space before
        /// <c>/&gt;</c>, and Windows line endings.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        public static void WritePackageVersions(string path)
        {
            (string Name, string Version)[] packages = [("FluentAssertions", "8.1.0"), ("MSTest", "4.0.2"), ("XmlEssentials", "1.0.0")];

            var visualStudioStyle = new XmlWriterOptions
            {
                EmptyElementStyle = XmlEmptyElementStyle.SelfClosingWithSpace,
                Indented = true,
                NewLine = "\r\n",
                OmitXmlDeclaration = true,
            };

            using FileStream file = File.Create(path);
            using var writer = new Utf8XmlWriter(file, visualStudioStyle);

            writer.WriteStartElement("Project");
            writer.WriteStartElement("PropertyGroup");
            writer.WriteElementBoolean("ManagePackageVersionsCentrally", true);
            writer.WriteEndElement();

            writer.WriteStartElement("ItemGroup");
            foreach ((string name, string version) in packages)
            {
                writer.WriteStartElement("PackageVersion");
                writer.WriteAttributeString("Include", name);
                writer.WriteAttributeString("Version", version);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        #endregion

    }

}
