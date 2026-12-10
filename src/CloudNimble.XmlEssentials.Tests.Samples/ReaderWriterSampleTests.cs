using System.Buffers;
using System.IO;
using System.IO.Pipelines;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 20 to 25 on the artifacts and compares what each prints or writes with the output the reader and writer
    /// guides show.
    /// </summary>
    [TestClass]
    public class ReaderWriterSampleTests
    {

        #region Fields

        private const string Declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";

        #endregion

        #region Public Methods

        [TestMethod]
        public void Sample20_ReadTokensAndValues()
        {
            SampleOutput.Capture(output => ReadTokensAndValues.Run(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"), output)).Should().Be(
                "47 readings, 1 missing\n" +
                "Hottest: 87.25 C at 12:30");
        }

        [TestMethod]
        public void Sample20_ReadTokensAndValues_TruncatedExport()
        {
            var act = () => ReadTokensAndValues.Run(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"), TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("Unexpected end of XML.");
        }

        [TestMethod]
        [DataRow("MN-340", "MN-340 costs 449.00")]
        [DataRow("TB-900", "TB-900 is not in the catalog")]
        public void Sample20_ReadTokensAndValues_FindPrice(string sku, string expected)
        {
            SampleOutput.Capture(output => ReadTokensAndValues.FindPrice(SampleArtifacts.GetPath("catalog/products.xml"), sku, output)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("order-status-response.xml", "State: Shipped\nTrackingNumber: CF-88412-7Q")]
        [DataRow("order-status-not-found.xml", "The service has no such order")]
        public void Sample20_ReadTokensAndValues_ReadOrderStatus(string file, string expected)
        {
            SampleOutput.Capture(output => ReadTokensAndValues.ReadOrderStatus(SampleArtifacts.GetPath($"soap/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("orders/purchase-order.xml", "Accepted purchase-order.xml: 39 elements")]
        [DataRow("orders/purchase-order-mismatched-tag.xml", "Rejected purchase-order-mismatched-tag.xml, line 16, column 29: End tag does not match start tag.")]
        [DataRow("orders/purchase-order-with-dtd.xml", "Rejected purchase-order-with-dtd.xml, line 2, column 1: DTD is not allowed.")]
        [DataRow("orders/purchase-order-latin1.xml", "Rejected purchase-order-latin1.xml, line 1, column 44: XmlEssentials is UTF-8 only. Declared encoding 'iso-8859-1' is not supported.")]
        [DataRow("feeds/release-notes-truncated.rss", "Rejected release-notes-truncated.rss, line 20, column 51: Unexpected end of XML.")]
        public void Sample21_ReadMarkupAndHandleErrors(string file, string expected)
        {
            SampleOutput.Capture(output => ReadMarkupAndHandleErrors.Run(SampleArtifacts.GetPath(file), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample21_ReadMarkupAndHandleErrors_ReadMarkup()
        {
            SampleOutput.Capture(output => ReadMarkupAndHandleErrors.ReadMarkup(SampleArtifacts.GetPath("feeds/engineering-blog.rss"), output)).Should().Be(
                "Stylesheet: href=\"/feed.xsl\" type=\"text/xsl\"\n" +
                "Barcode scanning on every Android phone: 257 bytes of HTML\n" +
                "The night stock valuation was off by one cent: 4,492 bytes of HTML\n" +
                "Searching 100,000 bins in under 200 ms: 176 bytes of HTML\n" +
                "Exporting empty bins: 158 bytes of HTML");
        }

        [TestMethod]
        public void Sample22_ReadFromSequencesAndStreams()
        {
            SampleOutput.Capture(output => ReadFromSequencesAndStreams.Run(SampleArtifacts.GetPath("feeds/engineering-blog.rss"), output)).Should().Be(
                "Contoso Engineering\n" +
                "Barcode scanning on every Android phone\n" +
                "The night stock valuation was off by one cent\n" +
                "Searching 100,000 bins in under 200 ms\n" +
                "Exporting empty bins\n" +
                "Largest buffer needed: 8192 bytes");
        }

        [TestMethod]
        public void Sample22_ReadFromSequencesAndStreams_EveryTokenFitsTheBuffer()
        {
            SampleOutput.Capture(output => ReadFromSequencesAndStreams.Run(SampleArtifacts.GetPath("feeds/release-notes.rss"), output)).Should().Be(
                "Contoso Inventory release notes\n" +
                "4.2.0: Barcode scanning on Android\n" +
                "4.1.3: Fixes rounding in stock valuation\n" +
                "4.1.2: Faster warehouse search\n" +
                "4.1.1: Fixes the export of empty bins\n" +
                "4.1.0: Cycle counts\n" +
                "4.0.2: Fixes sign-in with single sign-on\n" +
                "4.0.1: Fixes the date picker in Safari\n" +
                "4.0.0: Multiple warehouses\n" +
                "3.9.0: Supplier portal\n" +
                "3.8.1: Fixes CSV import of quoted fields\n" +
                "3.8.0: Reorder points\n" +
                "3.7.0: Dark theme\n" +
                "Largest buffer needed: 4096 bytes");
        }

        [TestMethod]
        public void Sample22_ReadFromSequencesAndStreams_TruncatedFeed()
        {
            using var output = new StringWriter { NewLine = "\n" };

            var act = () => ReadFromSequencesAndStreams.Run(SampleArtifacts.GetPath("feeds/release-notes-truncated.rss"), output);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("Unexpected end of XML.");
            output.ToString().Should().Be(
                "Contoso Inventory release notes\n" +
                "4.2.0: Barcode scanning on Android\n" +
                "4.1.3: Fixes rounding in stock valuation\n",
                "the reader hands over every token before the point where the feed breaks off");
        }

        [TestMethod]
        public async Task Sample22_ReadFromSequencesAndStreams_ReadRequestBody()
        {
            await using FileStream file = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"));
            PipeReader body = PipeReader.Create(file, new StreamPipeReaderOptions(bufferSize: 1024, minimumReadSize: 512));

            (await SampleOutput.CaptureAsync(output => ReadFromSequencesAndStreams.ReadRequestBody(body, output))).Should().Be("Received 48 readings");
        }

        [TestMethod]
        public async Task Sample22_ReadFromSequencesAndStreams_ReadRequestBody_Disconnected()
        {
            await using FileStream file = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"));
            PipeReader body = PipeReader.Create(file, new StreamPipeReaderOptions(bufferSize: 1024, minimumReadSize: 512));

            var act = () => ReadFromSequencesAndStreams.ReadRequestBody(body, TextWriter.Null);

            (await act.Should().ThrowExactlyAsync<XmlException>()).Which.Message.Should().Be("Unexpected end of XML.");
        }

        [TestMethod]
        public void Sample23_WriteElementsAndValues()
        {
            using var folder = new SampleFolder();

            WriteElementsAndValues.Run(folder.GetPath("shipment-1042.xml"));

            folder.ReadAllText("shipment-1042.xml").Should().Be(
                Declaration + "\n" +
                "<Shipment order=\"1042\">\n" +
                "  <Id>6f1c2e0a-8d3b-4a57-9e21-0c4b7d5f9a13</Id>\n" +
                "  <Shipped>2026-03-16T09:42:00+00:00</Shipped>\n" +
                "  <Carrier>Contoso Freight</Carrier>\n" +
                "  <Parcels>3</Parcels>\n" +
                "  <WeightKg>18.4</WeightKg>\n" +
                "  <Insured>true</Insured>\n" +
                "  <Handling>Monitors &amp; docks: keep upright, &lt;= 2 high</Handling>\n" +
                "  <SignedBy xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>\n" +
                "</Shipment>");
        }

        [TestMethod]
        public void Sample23_WriteElementsAndValues_WriteResponseBody()
        {
            var body = new ArrayBufferWriter<byte>();

            WriteElementsAndValues.WriteResponseBody(body);

            Encoding.UTF8.GetString(body.WrittenSpan).Should().Be(
                Declaration + "<OrderStatus><OrderId>1042</OrderId><State>Shipped</State><Shipped>2026-03-16T09:42:00+00:00</Shipped></OrderStatus>");
        }

        [TestMethod]
        public void Sample23_WriteElementsAndValues_WritePackageVersions()
        {
            using var folder = new SampleFolder();

            WriteElementsAndValues.WritePackageVersions(folder.GetPath("Directory.Packages.props"));

            folder.ReadAllText("Directory.Packages.props").Should().Be(
                "<Project>\r\n" +
                "  <PropertyGroup>\r\n" +
                "    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>\r\n" +
                "  </PropertyGroup>\r\n" +
                "  <ItemGroup>\r\n" +
                "    <PackageVersion Include=\"FluentAssertions\" Version=\"8.1.0\" />\r\n" +
                "    <PackageVersion Include=\"MSTest\" Version=\"4.0.2\" />\r\n" +
                "    <PackageVersion Include=\"XmlEssentials\" Version=\"1.0.0\" />\r\n" +
                "  </ItemGroup>\r\n" +
                "</Project>");
        }

        [TestMethod]
        public void Sample24_WriteNamespacesAndMarkup()
        {
            using var body = new MemoryStream();

            WriteNamespacesAndMarkup.Run(body, 1042);

            Encoding.UTF8.GetString(body.ToArray()).Should().Be(
                Declaration + "\n" +
                "<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\">\n" +
                "  <soap:Body>\n" +
                "    <GetOrderStatus xmlns=\"urn:contoso:orders:v1\">\n" +
                "      <OrderId>1042</OrderId>\n" +
                "    </GetOrderStatus>\n" +
                "  </soap:Body>\n" +
                "</soap:Envelope>");
        }

        [TestMethod]
        public void Sample24_WriteNamespacesAndMarkup_WriteFeed()
        {
            using var folder = new SampleFolder();

            WriteNamespacesAndMarkup.WriteFeed(folder.GetPath("feed.rss"));

            folder.ReadAllText("feed.rss").Should().Be(
                Declaration + "\n" +
                "<?xml-stylesheet href=\"/feed.xsl\" type=\"text/xsl\"?>\n" +
                "<rss version=\"2.0\" xmlns:atom=\"http://www.w3.org/2005/Atom\">\n" +
                "  <channel>\n" +
                "    <title>Contoso Engineering</title>\n" +
                "    <atom:link href=\"https://engineering.contoso.example/feed.rss\" rel=\"self\"/>\n" +
                "    <!-- Newest first -->\n" +
                "    <item>\n" +
                "      <title>Barcode scanning on every Android phone</title>\n" +
                "      <link>https://engineering.contoso.example/posts/barcode-scanning</link>\n" +
                "      <description><![CDATA[<p>Scan EAN-13 & Code 128 barcodes with the camera.</p>]]></description>\n" +
                "    </item>\n" +
                "    <item>\n" +
                "      <title>Searching 100,000 bins in under 200 ms</title>\n" +
                "      <link>https://engineering.contoso.example/posts/faster-search</link>\n" +
                "      <description><![CDATA[<p>Search now uses an index of bin labels & SKUs.</p>]]></description>\n" +
                "    </item>\n" +
                "  </channel>\n" +
                "</rss>");
        }

        [TestMethod]
        public async Task Sample25_ManageWriterLifetime()
        {
            using var body = new MemoryStream();

            await ManageWriterLifetime.Run(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"), body);

            Encoding.UTF8.GetString(body.ToArray()).Should().Be(
                Declaration + "\n" +
                "<Alarms>\n" +
                "  <Alarm sensor=\"boiler-1\">\n" +
                "    <Time>2026-03-14T12:00:00+00:00</Time>\n" +
                "    <Celsius>85.5</Celsius>\n" +
                "  </Alarm>\n" +
                "  <Alarm sensor=\"boiler-1\">\n" +
                "    <Time>2026-03-14T12:30:00+00:00</Time>\n" +
                "    <Celsius>87.25</Celsius>\n" +
                "  </Alarm>\n" +
                "  <Alarm sensor=\"boiler-1\">\n" +
                "    <Time>2026-03-14T13:30:00+00:00</Time>\n" +
                "    <Celsius>86</Celsius>\n" +
                "  </Alarm>\n" +
                "</Alarms>");
        }

        [TestMethod]
        public async Task Sample25_ManageWriterLifetime_TruncatedExport()
        {
            using var body = new MemoryStream();

            await ManageWriterLifetime.Run(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"), body);

            Encoding.UTF8.GetString(body.ToArray()).Should().Be(
                Declaration + "\n" +
                "<Alarms>\n" +
                "  <Incomplete>Unexpected end of XML. Path: /Reading | LineNumber: 17 | BytePositionInLine: 74.</Incomplete>\n" +
                "</Alarms>",
                "the client gets a complete document that says why the alarms stop, not a body cut off in the middle");
        }

        [TestMethod]
        public void Sample25_ManageWriterLifetime_WriteMessages()
        {
            SampleOutput.Capture(output => ManageWriterLifetime.WriteMessages(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "<PickRequest order=\"1042\" sku=\"KB-101\" quantity=\"4\"/>\n" +
                "<PickRequest order=\"1042\" sku=\"MS-220\" quantity=\"4\"/>\n" +
                "<PickRequest order=\"1042\" sku=\"MN-270\" quantity=\"2\"/>\n" +
                "<PickRequest order=\"1042\" sku=\"DK-310\" quantity=\"2\"/>\n" +
                "<PickRequest order=\"1042\" sku=\"HS-115\" quantity=\"3\"/>\n" +
                "<PickRequest order=\"1042\" sku=\"CB-005\" quantity=\"6\"/>");
        }

        [TestMethod]
        public void Sample25_ManageWriterLifetime_WriteMessages_NilOrder()
        {
            var act = () => ManageWriterLifetime.WriteMessages(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        #endregion

    }

}
