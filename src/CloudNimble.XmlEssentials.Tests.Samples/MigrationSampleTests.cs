using System.Buffers;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 40 to 46 on the artifacts and compares what each prints or writes with the output the migration guides and
    /// the conversion guide show.
    /// </summary>
    [TestClass]
    public class MigrationSampleTests
    {

        #region Public Methods

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer()
        {
            SampleOutput.Capture(output => MigrateFromXmlSerializer.Run(SampleArtifacts.GetPath("archive/purchase-order-2019.xml"), output)).Should().Be(
                "Order 1042 from Contoso Pharmacy\n" +
                "  KB-101: Wireless keyboard\n" +
                "  MS-220: Ergonomic mouse\n" +
                "  MN-270: 27-inch monitor");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_NilOrder()
        {
            var act = () => MigrateFromXmlSerializer.Run(SampleArtifacts.GetPath("archive/nil-purchase-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        [DataRow("payment-card.xml", "CardPayment: 1465.28")]
        [DataRow("payment-transfer.xml", "BankTransfer: 1053.00")]
        public void Sample40_MigrateFromXmlSerializer_ReadPayment(string file, string expected)
        {
            SampleOutput.Capture(output => MigrateFromXmlSerializer.ReadPayment(SampleArtifacts.GetPath($"archive/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadPayment_Nil()
        {
            var act = () => MigrateFromXmlSerializer.ReadPayment(SampleArtifacts.GetPath("archive/nil-payment.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil payment.");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadReservation()
        {
            SampleOutput.Capture(output => MigrateFromXmlSerializer.ReadReservation(SampleArtifacts.GetPath("bookings/reservation-204.xml"), output)).Should().Be(
                "Ada Lovelace, room 204, 3 nights\n" +
                "  Room: 420.00\n" +
                "  Breakfast: 45.50\n" +
                "  Parking: 36.00\n" +
                "  Total: 501.50");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadReservation_Nil()
        {
            var act = () => MigrateFromXmlSerializer.ReadReservation(SampleArtifacts.GetPath("bookings/nil-reservation.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil booking.");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadStoredText()
        {
            SampleOutput.Capture(output => MigrateFromXmlSerializer.ReadStoredText(SampleArtifacts.GetPath("archive/shipment-from-database.xml"), output)).Should().Be(
                "Contoso Freight: PKG-1, PKG-2\n" +
                "Shipped 2026-03-14 09:30:00Z (Utc), InTransit\n" +
                "No tracking number: True");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadStoredText_Nil()
        {
            var act = () => MigrateFromXmlSerializer.ReadStoredText(SampleArtifacts.GetPath("archive/nil-shipment-from-database.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The text holds a nil shipment.");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_ReadStoredText_BytesAreRefused()
        {
            var act = () => XmlSerializer.Deserialize<CloudNimble.XmlEssentials.Samples.Models.Migration.ArchivedShipment>(
                File.ReadAllBytes(SampleArtifacts.GetPath("archive/shipment-from-database.xml")));

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                "XmlEssentials is UTF-8 only. Declared encoding 'utf-16' is not supported. Path: /Shipment | LineNumber: 1 | BytePositionInLine: 40.");
        }

        [TestMethod]
        public async Task Sample40_MigrateFromXmlSerializer_ResaveAsync()
        {
            using var destination = new MemoryStream();

            await MigrateFromXmlSerializer.ResaveAsync(SampleArtifacts.GetPath("archive/purchase-order-2019.xml"), destination);

            Encoding.UTF8.GetString(destination.ToArray()).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><purchaseOrder id=\"1042\"><customer>Contoso Pharmacy</customer><items>" +
                "<item sku=\"KB-101\">Wireless keyboard</item><item sku=\"MS-220\">Ergonomic mouse</item><item sku=\"MN-270\">27-inch monitor</item>" +
                "</items></purchaseOrder>");
        }

        [TestMethod]
        public async Task Sample40_MigrateFromXmlSerializer_ResaveAsync_NilOrder()
        {
            using var destination = new MemoryStream();

            var act = () => MigrateFromXmlSerializer.ResaveAsync(SampleArtifacts.GetPath("archive/nil-purchase-order.xml"), destination);

            (await act.Should().ThrowExactlyAsync<InvalidDataException>()).Which.Message.Should().Be("The file holds a nil order.");
            destination.Length.Should().Be(0);
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_WriteShipment_Bcl()
        {
            using var folder = new SampleFolder();

            MigrateFromXmlSerializer.WriteShipment(folder.GetPath("shipment.xml"), new XmlSerializerOptions(XmlSerializerDefaults.Bcl) { NewLine = "\n" });

            folder.ReadAllText("shipment.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Shipment xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">\n" +
                "  <Carrier>Contoso Freight</Carrier>\n" +
                "  <Insured>true</Insured>\n" +
                "  <Packages>\n" +
                "    <string>PKG-1</string>\n" +
                "    <string>PKG-2</string>\n" +
                "  </Packages>\n" +
                "  <ShippedOn>2026-03-14T09:30:00Z</ShippedOn>\n" +
                "  <Status>InTransit</Status>\n" +
                "  <Weight>12.50</Weight>\n" +
                "</Shipment>");
        }

        [TestMethod]
        public void Sample40_MigrateFromXmlSerializer_WriteShipment_Defaults()
        {
            using var folder = new SampleFolder();

            MigrateFromXmlSerializer.WriteShipment(folder.GetPath("shipment.xml"), new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" });

            folder.ReadAllText("shipment.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Shipment>\n" +
                "  <Carrier>Contoso Freight</Carrier>\n" +
                "  <Insured>true</Insured>\n" +
                "  <Packages>PKG-1</Packages>\n" +
                "  <Packages>PKG-2</Packages>\n" +
                "  <ShippedOn>2026-03-14T09:30:00Z</ShippedOn>\n" +
                "  <Status>InTransit</Status>\n" +
                "  <TrackingNumber xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>\n" +
                "  <Weight>12.50</Weight>\n" +
                "</Shipment>");
        }

        [TestMethod]
        public void Sample41_MigrateFromXmlReader()
        {
            using FileStream body = File.OpenRead(SampleArtifacts.GetPath("catalog/inventory.xml"));

            SampleOutput.Capture(output => MigrateFromXmlReader.Run(body, output)).Should().Be(
                "Reorder MS-220: 6 on hand\n" +
                "Reorder DK-310: 0 on hand");
        }

        [TestMethod]
        public void Sample41_MigrateFromXmlReader_Dtd()
        {
            using FileStream body = File.OpenRead(SampleArtifacts.GetPath("orders/purchase-order-with-dtd.xml"));

            var act = () => MigrateFromXmlReader.Run(body, TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("DTD is not allowed.");
        }

        [TestMethod]
        public void Sample42_MigrateFromXmlWriter()
        {
            using var folder = new SampleFolder();

            MigrateFromXmlWriter.Run(folder.GetPath("price-list.xml"));

            folder.ReadAllText("price-list.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<inv:PriceList xmlns:inv=\"urn:contoso:inventory\">\n" +
                "  <inv:Item sku=\"KB-101\">\n" +
                "    <inv:Name>Wireless keyboard</inv:Name>\n" +
                "    <inv:Price>49.95</inv:Price>\n" +
                "    <inv:InStock>true</inv:InStock>\n" +
                "    <inv:Notes><![CDATA[<b>Ships in 2 days</b>]]></inv:Notes>\n" +
                "  </inv:Item>\n" +
                "  <inv:Item sku=\"DK-310\">\n" +
                "    <inv:Name>USB-C dock &amp; charger</inv:Name>\n" +
                "    <inv:Price>129.99</inv:Price>\n" +
                "    <inv:InStock>false</inv:InStock>\n" +
                "    <inv:Notes><![CDATA[<i>Back in April</i>]]></inv:Notes>\n" +
                "  </inv:Item>\n" +
                "</inv:PriceList>");
        }

        [TestMethod]
        public void Sample42_MigrateFromXmlWriter_WriteResponseBody()
        {
            var body = new ArrayBufferWriter<byte>();

            MigrateFromXmlWriter.WriteResponseBody(body);

            Encoding.UTF8.GetString(body.WrittenSpan).Should().Be("<Item sku=\"KB-101\">Wireless keyboard</Item>");
        }

        [TestMethod]
        public void Sample43_MigrateFromXDocument()
        {
            SampleOutput.Capture(output => MigrateFromXDocument.Run(SampleArtifacts.GetPath("config/web.config"), output)).Should().Be(
                "Theme = dark\n" +
                "PageSize = 20\n" +
                "SupportEmail = help@contoso.example\n" +
                "Connection string: Orders\n" +
                "Connection string: Reporting");
        }

        [TestMethod]
        public void Sample43_MigrateFromXDocument_FindTargetFrameworks()
        {
            SampleOutput.Capture(output => MigrateFromXDocument.FindTargetFrameworks(SampleArtifacts.GetPath("config/web.config"), output)).Should().Be(
                "<compilation> targets 4.8\n" +
                "<httpRuntime> targets 4.8");
        }

        [TestMethod]
        public void Sample43_MigrateFromXDocument_PrepareForProduction()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("config/web.config");

            MigrateFromXDocument.PrepareForProduction(path);

            File.ReadAllText(path).Should().Be(
                "<configuration>\n" +
                "  <!-- Settings for the storefront. The keys are read at startup. -->\n" +
                "  <appSettings>\n" +
                "    <clear />\n" +
                "    <add key=\"Theme\" value=\"dark\" />\n" +
                "    <add key=\"PageSize\" value=\"50\" />\n" +
                "    <add key=\"SupportEmail\" value=\"help@contoso.example\" />\n" +
                "  </appSettings>\n" +
                "  <connectionStrings>\n" +
                "    <add name=\"Orders\" connectionString=\"Server=sql01;Database=Orders;Integrated Security=true\" />\n" +
                "    <add name=\"Reporting\" connectionString=\"Server=sql02;Database=Reporting;Integrated Security=true\" />\n" +
                "  </connectionStrings>\n" +
                "  <system.web>\n" +
                "    <compilation debug=\"false\" targetFramework=\"4.8\" />\n" +
                "    <httpRuntime targetFramework=\"4.8\" maxRequestLength=\"4096\" />\n" +
                "  </system.web>\n" +
                "</configuration>",
                "only the two values change; the line feed after the document element is outside it, and the tree doesn't keep it");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("catalog/catalog-item-7.xml");

            ComingFromSystemTextJson.Run(path, 29.95m);

            File.ReadAllText(path).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<catalogItem>\n" +
                "  <displayName>Desk lamp</displayName>\n" +
                "  <id>7</id>\n" +
                "  <inStock>true</inStock>\n" +
                "  <tags>office</tags>\n" +
                "  <tags>lighting</tags>\n" +
                "  <unitPrice>29.95</unitPrice>\n" +
                "</catalogItem>");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson_NilItem()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("catalog/nil-catalog-item.xml");

            var act = () => ComingFromSystemTextJson.Run(path, 29.95m);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil item.");
            File.ReadAllText(path).Should().Be(File.ReadAllText(SampleArtifacts.GetPath("catalog/nil-catalog-item.xml")), "the item is not written back");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson_CheckStock()
        {
            SampleOutput.Capture(output => ComingFromSystemTextJson.CheckStock(SampleArtifacts.GetPath("catalog/catalog-item-7.xml"), output)).Should().Be(
                "unitPrice holds the text '34.95', and GetDecimal reads 34.95\n" +
                "inStock holds the text 'true', and GetBoolean reads True\n" +
                "Ten cost 349.50");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson_ReadDraft()
        {
            SampleOutput.Capture(output => ComingFromSystemTextJson.ReadDraft(SampleArtifacts.GetPath("catalog/catalog-item-draft.xml"), output)).Should().Be(
                "Item 12\n" +
                "Description is null: True\n" +
                "DisplayName is empty: True");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson_ReadDraft_NilItem()
        {
            var act = () => ComingFromSystemTextJson.ReadDraft(SampleArtifacts.GetPath("catalog/nil-catalog-item.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil item.");
        }

        [TestMethod]
        public void Sample44_ComingFromSystemTextJson_WriteArticle()
        {
            using var folder = new SampleFolder();

            ComingFromSystemTextJson.WriteArticle(folder.GetPath("article.xml"));

            folder.ReadAllText("article.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<article xmlns=\"urn:contoso:blog\" id=\"12\">\n" +
                "  <author email=\"ada@contoso.com\">Ada</author>\n" +
                "  <tags>\n" +
                "    <tag>xml</tag>\n" +
                "    <tag>dotnet</tag>\n" +
                "  </tags>\n" +
                "  <headline>Reading XML as UTF-8</headline>\n" +
                "</article>");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal()
        {
            SampleOutput.Capture(SystemTextXmlProposal.Run).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><Person><Age>30</Age><Name>Alice</Name></Person>\n" +
                "Contact { Age = 30, Name = Alice }\n" +
                "Contact { Age = 0, Name = Bob }\n" +
                "Contact { Age = 30, Name = Alice }");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_NamespaceMapping()
        {
            SampleOutput.Capture(SystemTextXmlProposal.NamespaceMapping).Should().Be(
                "<Person xmlns=\"http://example.com/person\" age=\"30\">\n" +
                "  <Address xmlns=\"http://example.com/address\">\n" +
                "    <City>Seattle</City>\n" +
                "    <Country>US</Country>\n" +
                "  </Address>\n" +
                "  <FullName>Alice</FullName>\n" +
                "</Person>");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_Polymorphism()
        {
            SampleOutput.Capture(SystemTextXmlProposal.Polymorphism).Should().Be(
                "<Catalog>\n" +
                "  <Items>\n" +
                "    <Book>\n" +
                "      <Title>Clean Code</Title>\n" +
                "      <Author>Robert C. Martin</Author>\n" +
                "    </Book>\n" +
                "    <DVD>\n" +
                "      <Title>The Matrix</Title>\n" +
                "      <Runtime>136</Runtime>\n" +
                "    </DVD>\n" +
                "  </Items>\n" +
                "</Catalog>");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_ReadInChunks()
        {
            SampleOutput.Capture(SystemTextXmlProposal.ReadInChunks).Should().Be(
                "Token: StartElement, Depth: 0, Consumed: 17\n" +
                "Token: StartElement, Depth: 1, Consumed: 23\n" +
                "Token: Text, Depth: 2, Consumed: 8\n" +
                "Token: EndElement, Depth: 1, Consumed: 15\n" +
                "Token: StartElement, Depth: 1, Consumed: 21\n" +
                "Token: Text, Depth: 2, Consumed: 5\n" +
                "Token: EndElement, Depth: 1, Consumed: 12\n" +
                "Token: EndElement, Depth: 0, Consumed: 20");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_ReadSequence()
        {
            SampleOutput.Capture(SystemTextXmlProposal.ReadSequence).Should().Be("Contact { Age = 41, Name = Carol }");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_ReaderNamespaces()
        {
            SampleOutput.Capture(SystemTextXmlProposal.ReaderNamespaces).Should().Be("value");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_SourceGeneration()
        {
            SampleOutput.Capture(SystemTextXmlProposal.SourceGeneration).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><OrderLine sku=\"KB-01\">Keyboard</OrderLine>\n" +
                "OrderLine { Description = Keyboard, Sku = KB-01 }\n" +
                "OrderLine { Description = Keyboard, Sku = KB-01 }");
        }

        [TestMethod]
        public void Sample45_SystemTextXmlProposal_WriterNamespaces()
        {
            SampleOutput.Capture(SystemTextXmlProposal.WriterNamespaces).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<root xmlns:ns=\"http://example.com\" xmlns=\"http://example.com/default\">\n" +
                "  <ns:Child ns:id=\"42\">Hello</ns:Child>\n" +
                "</root>");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson()
        {
            SampleOutput.Capture(output => ConvertBetweenXmlAndJson.Run(SampleArtifacts.GetPath("shipping/delivery-1042.xml"), output)).Should().Be(
                "{\n" +
                "  \"carrier\": \"Contoso Freight\",\n" +
                "  \"id\": 1042,\n" +
                "  \"items\": [\n" +
                "    \"Keyboard\",\n" +
                "    \"Mouse\",\n" +
                "    \"Monitor stand\"\n" +
                "  ],\n" +
                "  \"signed\": true,\n" +
                "  \"weight\": 4.75\n" +
                "}");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson_JsonToXml()
        {
            SampleOutput.Capture(output => ConvertBetweenXmlAndJson.JsonToXml(SampleArtifacts.GetPath("shipping/delivery-1042.json"), output)).Should().Be(
                "<delivery id=\"1042\">\n" +
                "  <carrier>Contoso Freight</carrier>\n" +
                "  <item>Keyboard</item>\n" +
                "  <item>Mouse</item>\n" +
                "  <item>Monitor stand</item>\n" +
                "  <signed>true</signed>\n" +
                "  <weight>4.75</weight>\n" +
                "</delivery>");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson_SourceGenerated()
        {
            using var body = new MemoryStream();

            ConvertBetweenXmlAndJson.SourceGenerated(SampleArtifacts.GetPath("shipping/delivery-1042.xml"), body);

            Encoding.UTF8.GetString(body.ToArray()).Should().Be(
                "{\"carrier\":\"Contoso Freight\",\"id\":1042,\"items\":[\"Keyboard\",\"Mouse\",\"Monitor stand\"],\"signed\":true,\"weight\":4.75}");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson_TreeToJson()
        {
            SampleOutput.Capture(output => ConvertBetweenXmlAndJson.TreeToJson(SampleArtifacts.GetPath("shipping/delivery-1042.xml"), output)).Should().Be(
                "{\n" +
                "  \"delivery\": {\n" +
                "    \"@id\": \"1042\",\n" +
                "    \"carrier\": \"Contoso Freight\",\n" +
                "    \"recipient\": {\n" +
                "      \"name\": \"Contoso Pharmacy\",\n" +
                "      \"phone\": \"\\u002B1 206 555 0142\"\n" +
                "    },\n" +
                "    \"item\": [\n" +
                "      \"Keyboard\",\n" +
                "      \"Mouse\",\n" +
                "      \"Monitor stand\"\n" +
                "    ],\n" +
                "    \"signed\": \"true\",\n" +
                "    \"weight\": \"4.75\",\n" +
                "    \"instructions\": {\n" +
                "      \"@lang\": \"en\",\n" +
                "      \"#text\": \"Leave at \\u003Cb\\u003Edock 4\\u003C/b\\u003E\"\n" +
                "    },\n" +
                "    \"photo\": null\n" +
                "  }\n" +
                "}");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson_TreeToXml()
        {
            SampleOutput.Capture(output => ConvertBetweenXmlAndJson.TreeToXml(SampleArtifacts.GetPath("shipping/delivery-1042.json"), "delivery", output)).Should().Be(
                "<delivery>\n" +
                "  <carrier>Contoso Freight</carrier>\n" +
                "  <recipient>\n" +
                "    <name>Contoso Pharmacy</name>\n" +
                "    <phone>+1 206 555 0142</phone>\n" +
                "  </recipient>\n" +
                "  <id>1042</id>\n" +
                "  <items>Keyboard</items>\n" +
                "  <items>Mouse</items>\n" +
                "  <items>Monitor stand</items>\n" +
                "  <signed>true</signed>\n" +
                "  <weight>4.75</weight>\n" +
                "  <instructions lang=\"en\">Leave at dock 4</instructions>\n" +
                "</delivery>");
        }

        [TestMethod]
        public void Sample46_ConvertBetweenXmlAndJson_TreeToXml_JsonNull()
        {
            var act = () => ConvertBetweenXmlAndJson.TreeToXml(SampleArtifacts.GetPath("shipping/delivery-null.json"), "delivery", TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds JSON null.");
        }

        #endregion

    }

}
