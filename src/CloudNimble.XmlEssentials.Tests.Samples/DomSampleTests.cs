using System.IO;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 26 to 30 on the artifacts and compares what each prints or writes with the output the DOM guides show.
    /// </summary>
    [TestClass]
    public class DomSampleTests
    {

        #region Fields

        private const string Declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";

        #endregion

        #region Public Methods

        [TestMethod]
        public void Sample26_ParseWithXmlDocument()
        {
            SampleOutput.Capture(output => ParseWithXmlDocument.Run(SampleArtifacts.GetPath("config/appsettings.xml"), output)).Should().Be(
                "Theme: dark\n" +
                "Page size: 20");
        }

        [TestMethod]
        public async Task Sample26_ParseWithXmlDocument_ReadRequestBody()
        {
            await using FileStream body = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"));

            (await SampleOutput.CaptureAsync(output => ParseWithXmlDocument.ReadRequestBody(body, output))).Should().Be("plant-3: 47 readings, 1 missing");
        }

        [TestMethod]
        public async Task Sample26_ParseWithXmlDocument_ReadRequestBody_Disconnected()
        {
            await using FileStream body = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"));

            var act = () => ParseWithXmlDocument.ReadRequestBody(body, TextWriter.Null);

            (await act.Should().ThrowExactlyAsync<XmlException>()).Which.Message.Should().Be("Unexpected end of XML.");
        }

        [TestMethod]
        [DataRow("purchase-order.xml", "Accepted purchase-order.xml: a PurchaseOrder")]
        [DataRow("purchase-order-mismatched-tag.xml", "Rejected purchase-order-mismatched-tag.xml")]
        [DataRow("purchase-order-with-dtd.xml", "Rejected purchase-order-with-dtd.xml")]
        public void Sample26_ParseWithXmlDocument_AcceptUpload(string file, string expected)
        {
            SampleOutput.Capture(output => ParseWithXmlDocument.AcceptUpload(SampleArtifacts.GetPath($"orders/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample26_ParseWithXmlDocument_ParseEachItem()
        {
            SampleOutput.Capture(output => ParseWithXmlDocument.ParseEachItem(SampleArtifacts.GetPath("feeds/release-notes.rss"), output)).Should().Be(
                "4.1.3: Fixes rounding in stock valuation\n" +
                "4.1.1: Fixes the export of empty bins\n" +
                "4.0.2: Fixes sign-in with single sign-on\n" +
                "4.0.1: Fixes the date picker in Safari\n" +
                "3.8.1: Fixes CSV import of quoted fields");
        }

        [TestMethod]
        public void Sample27_QueryWithXmlElement()
        {
            SampleOutput.Capture(output => QueryWithXmlElement.Run(SampleArtifacts.GetPath("catalog/products.xml"), 50m, output)).Should().Be(
                "Northwind Electronics, under 50:\n" +
                "  KB-101 Wireless keyboard\n" +
                "  MS-220 Ergonomic mouse\n" +
                "  CB-005 HDMI cable, 2 m\n" +
                "  CB-012 USB-C cable, 1 m\n" +
                "  LS-020 Laptop stand");
        }

        [TestMethod]
        [DataRow("editor-settings.xml", "Theme: Dark\nFont: Cascadia Code, 14 pt\nDensity: compact")]
        [DataRow("editor-settings-plain.xml", "Theme: Dark\nDensity: normal")]
        public void Sample27_QueryWithXmlElement_ReadSettings(string file, string expected)
        {
            SampleOutput.Capture(output => QueryWithXmlElement.ReadSettings(SampleArtifacts.GetPath($"config/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("purchase-order.xml", "Every quantity is a number")]
        [DataRow("purchase-order-bad-quantity.xml", "DK-310: 'two' is not a quantity\n1 line(s) to fix")]
        public void Sample27_QueryWithXmlElement_CheckQuantities(string file, string expected)
        {
            SampleOutput.Capture(output => QueryWithXmlElement.CheckQuantities(SampleArtifacts.GetPath($"orders/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample27_QueryWithXmlElement_IndexArticle()
        {
            SampleOutput.Capture(output => QueryWithXmlElement.IndexArticle(SampleArtifacts.GetPath("help/save-your-work.xml"), output)).Should().Be(
                "Search text: Press Ctrl+S to save. Saved files go to Documents/Contoso.\n" +
                "Markup: <Paragraph>Press <Key>Ctrl</Key>+<Key>S</Key> to save. Saved files go to <Path>Documents/Contoso</Path>.</Paragraph>");
        }

        [TestMethod]
        public void Sample28_WriteAndConvertXmlDocument()
        {
            using var folder = new SampleFolder();

            WriteAndConvertXmlDocument.Run(SampleArtifacts.GetPath("soap/order-status-response.xml"), folder.GetPath("order-status.xml"));

            folder.ReadAllText("order-status.xml").Should().Be(
                Declaration + "\n" +
                "<OrderStatus xmlns=\"urn:contoso:orders:v1\">\n" +
                "  <OrderId>1042</OrderId>\n" +
                "  <State>Shipped</State>\n" +
                "  <Carrier>Contoso Freight</Carrier>\n" +
                "  <TrackingNumber>CF-88412-7Q</TrackingNumber>\n" +
                "  <Shipped>2026-03-16T09:42:00Z</Shipped>\n" +
                "</OrderStatus>");
        }

        [TestMethod]
        [DataRow("order-status-response.xml", "Order 1042 is Shipped, tracking number CF-88412-7Q")]
        [DataRow("order-status-not-found.xml", "The service has no such order")]
        public void Sample28_WriteAndConvertXmlDocument_ReadPayload(string file, string expected)
        {
            SampleOutput.Capture(output => WriteAndConvertXmlDocument.ReadPayload(SampleArtifacts.GetPath($"soap/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample28_WriteAndConvertXmlDocument_Minify()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("orders/purchase-order.xml");

            WriteAndConvertXmlDocument.Minify(path);

            folder.ReadAllText("purchase-order.xml").Should().Be(
                Declaration +
                "<PurchaseOrder><Id>1042</Id><Customer>Contoso Pharmacy</Customer><Placed>2026-03-14</Placed>" +
                "<ShipTo><Street>4100 Harbor Way</Street><City>Seattle</City><Region>WA</Region><PostalCode>98134</PostalCode></ShipTo>" +
                "<Line><Sku>KB-101</Sku><Description>Wireless keyboard</Description><Quantity>4</Quantity><UnitPrice>49.95</UnitPrice></Line>" +
                "<Line><Sku>MS-220</Sku><Description>Ergonomic mouse</Description><Quantity>4</Quantity><UnitPrice>34.50</UnitPrice></Line>" +
                "<Line><Sku>MN-270</Sku><Description>27-inch monitor</Description><Quantity>2</Quantity><UnitPrice>289.00</UnitPrice></Line>" +
                "<Line><Sku>DK-310</Sku><Description>USB-C dock</Description><Quantity>2</Quantity><UnitPrice>129.99</UnitPrice></Line>" +
                "<Line><Sku>HS-115</Sku><Description>Noise-cancelling headset</Description><Quantity>3</Quantity><UnitPrice>79.00</UnitPrice></Line>" +
                "<Line><Sku>CB-005</Sku><Description>HDMI cable, 2 m</Description><Quantity>6</Quantity><UnitPrice>8.75</UnitPrice></Line>" +
                "</PurchaseOrder>");
        }

        [TestMethod]
        public void Sample28_WriteAndConvertXmlDocument_CopyToTree()
        {
            SampleOutput.Capture(output => WriteAndConvertXmlDocument.CopyToTree(SampleArtifacts.GetPath("catalog/products.xml"), output)).Should().Be(
                "<product sku=\"KB-101\" sale-price=\"44.95\"><title>Wireless keyboard</title><unit-price>49.95</unit-price></product>");
        }

        [TestMethod]
        public void Sample29_BuildWithXmlNode()
        {
            using var folder = new SampleFolder();

            BuildWithXmlNode.Run(folder.GetPath("sitemap.xml"));

            folder.ReadAllText("sitemap.xml").Should().Be(
                Declaration + "\n" +
                "<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">\n" +
                "  <url>\n" +
                "    <loc>https://inventory.contoso.example/</loc>\n" +
                "    <lastmod>2026-03-16</lastmod>\n" +
                "    <xhtml:link rel=\"alternate\" hreflang=\"fr\" href=\"https://inventory.contoso.example/fr/\"/>\n" +
                "  </url>\n" +
                "  <url>\n" +
                "    <loc>https://inventory.contoso.example/pricing</loc>\n" +
                "    <lastmod>2026-02-02</lastmod>\n" +
                "    <xhtml:link rel=\"alternate\" hreflang=\"fr\" href=\"https://inventory.contoso.example/fr/tarifs\"/>\n" +
                "  </url>\n" +
                "  <url>\n" +
                "    <loc>https://inventory.contoso.example/releases</loc>\n" +
                "    <lastmod>2026-03-16</lastmod>\n" +
                "  </url>\n" +
                "</urlset>");
        }

        [TestMethod]
        public void Sample30_ChangeWithXmlNode()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("build/Contoso.Inventory.Api.csproj");

            ChangeWithXmlNode.Run(path, "Serilog.AspNetCore", "9.0.1");

            folder.ReadAllText("Contoso.Inventory.Api.csproj").Should().Be(
                Original()[..^1].Replace("Include=\"Serilog.AspNetCore\" Version=\"9.0.0\"", "Include=\"Serilog.AspNetCore\" Version=\"9.0.1\""),
                "the tree keeps the comment, the blank lines and the indentation, and writes the root element without the line end after it");
        }

        [TestMethod]
        public void Sample30_ChangeWithXmlNode_AddReference()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("build/Contoso.Inventory.Api.csproj");

            ChangeWithXmlNode.Run(path, "Polly", "8.5.2");

            folder.ReadAllText("Contoso.Inventory.Api.csproj").Should().Be(
                Original()[..^1].Replace(
                    "    <PackageReference Include=\"XmlEssentials\" Version=\"1.0.0\" />\n",
                    "    <PackageReference Include=\"XmlEssentials\" Version=\"1.0.0\" />\n    <PackageReference Include=\"Polly\" Version=\"8.5.2\" />\n"));
        }

        [TestMethod]
        public void Sample30_ChangeWithXmlNode_RemoveReference()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("build/Contoso.Inventory.Api.csproj");

            ChangeWithXmlNode.RemoveReference(path, "Serilog.AspNetCore");

            folder.ReadAllText("Contoso.Inventory.Api.csproj").Should().Be(
                Original()[..^1].Replace("    <PackageReference Include=\"Serilog.AspNetCore\" Version=\"9.0.0\" />\n", ""));
        }

        [TestMethod]
        public void Sample30_ChangeWithXmlNode_AddReference_NoIndentation()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("build/Contoso.Inventory.Generated.csproj");

            ChangeWithXmlNode.Run(path, "Polly", "8.5.2");

            folder.ReadAllText("Contoso.Inventory.Generated.csproj").Should().Be(
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework><RootNamespace>Contoso.Inventory.Generated</RootNamespace></PropertyGroup>" +
                "<ItemGroup><PackageReference Include=\"Serilog\" Version=\"4.2.0\" /><PackageReference Include=\"XmlEssentials\" Version=\"1.0.0\" /><PackageReference Include=\"Polly\" Version=\"8.5.2\" /></ItemGroup></Project>",
                "a file with no indentation gets the new reference and no copy of another reference");
        }

        [TestMethod]
        public void Sample30_ChangeWithXmlNode_RemoveReference_NoIndentation()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("build/Contoso.Inventory.Generated.csproj");

            ChangeWithXmlNode.RemoveReference(path, "XmlEssentials");

            folder.ReadAllText("Contoso.Inventory.Generated.csproj").Should().Be(
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework><RootNamespace>Contoso.Inventory.Generated</RootNamespace></PropertyGroup>" +
                "<ItemGroup><PackageReference Include=\"Serilog\" Version=\"4.2.0\" /></ItemGroup></Project>",
                "a file with no indentation loses only the reference, not the one before it");
        }

        #endregion

        #region Private Methods

        private static string Original()
        {
            return File.ReadAllText(SampleArtifacts.GetPath("build/Contoso.Inventory.Api.csproj"));
        }

        #endregion

    }

}
