using System.IO;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using CloudNimble.XmlEssentials.Samples.Models.Fulfillment;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Advanced = CloudNimble.XmlEssentials.Samples.Models.Advanced;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 31 to 36 on the artifacts and compares what each prints or writes with the output the source generation,
    /// Native AOT, converter, and XSD guides show.
    /// </summary>
    [TestClass]
    public class AdvancedSampleTests
    {

        #region Public Methods

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration()
        {
            SampleOutput.Capture(output => ReflectionVsSourceGeneration.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042 from Contoso Pharmacy: 6 lines\n" +
                "Read with reflection: True");
        }

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration_Interceptors()
        {
            SampleOutput.Capture(output => ReflectionVsSourceGeneration.Interceptors(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042 from Contoso Pharmacy: 6 lines");
        }

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration_SourceGeneration()
        {
            SampleOutput.Capture(output => ReflectionVsSourceGeneration.SourceGeneration(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042 from Contoso Pharmacy: 6 lines");
        }

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration_NilOrder()
        {
            var act = () => ReflectionVsSourceGeneration.Run(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration_Interceptors_NilOrder()
        {
            var act = () => ReflectionVsSourceGeneration.Interceptors(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample31_ReflectionVsSourceGeneration_SourceGeneration_NilOrder()
        {
            var act = () => ReflectionVsSourceGeneration.SourceGeneration(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample32_UseSourceGeneration()
        {
            SampleOutput.Capture(output => UseSourceGeneration.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042 from Contoso Pharmacy\n" +
                "  4 x Wireless keyboard at 49.95\n" +
                "  4 x Ergonomic mouse at 34.50\n" +
                "  2 x 27-inch monitor at 289.00\n" +
                "  2 x USB-C dock at 129.99\n" +
                "  3 x Noise-cancelling headset at 79.00\n" +
                "  6 x HDMI cable, 2 m at 8.75\n" +
                "Total: 1465.28");
        }

        [TestMethod]
        public void Sample32_UseSourceGeneration_NilOrder()
        {
            var act = () => UseSourceGeneration.Run(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample32_UseSourceGeneration_WriteInvoice()
        {
            using var folder = new SampleFolder();

            UseSourceGeneration.WriteInvoice(SampleArtifacts.GetPath("orders/purchase-order.xml"), folder.GetPath("invoice-1042.xml"));

            folder.ReadAllText("invoice-1042.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Invoice>\n" +
                "  <Number>INV-1042</Number>\n" +
                "  <OrderId>1042</OrderId>\n" +
                "  <BillTo>Contoso Pharmacy</BillTo>\n" +
                "  <Issued>2026-03-14</Issued>\n" +
                "  <Due>2026-04-13</Due>\n" +
                "  <Amount>1465.28</Amount>\n" +
                "</Invoice>");
        }

        [TestMethod]
        public void Sample32_UseSourceGeneration_WriteInvoice_NilOrder()
        {
            using var folder = new SampleFolder();

            var act = () => UseSourceGeneration.WriteInvoice(SampleArtifacts.GetPath("orders/nil-order.xml"), folder.GetPath("invoice.xml"));

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
            File.Exists(folder.GetPath("invoice.xml")).Should().BeFalse("no invoice is written for an order that isn't there");
        }

        [TestMethod]
        public void Sample33_SourceGenerationModes()
        {
            using var body = new MemoryStream();

            SourceGenerationModes.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), body);

            Encoding.UTF8.GetString(body.ToArray()).Should().Be(
                "<packing-slip><order-id>1042</order-id>" +
                "<ship-to><street>4100 Harbor Way</street><city>Seattle</city><region>WA</region><postal-code>98134</postal-code></ship-to>" +
                "<item><sku>KB-101</sku><quantity>4</quantity></item>" +
                "<item><sku>MS-220</sku><quantity>4</quantity></item>" +
                "<item><sku>MN-270</sku><quantity>2</quantity></item>" +
                "<item><sku>DK-310</sku><quantity>2</quantity></item>" +
                "<item><sku>HS-115</sku><quantity>3</quantity></item>" +
                "<item><sku>CB-005</sku><quantity>6</quantity></item>" +
                "</packing-slip>");
        }

        [TestMethod]
        public void Sample33_SourceGenerationModes_DescribeOrderFormat()
        {
            SampleOutput.Capture(SourceGenerationModes.DescribeOrderFormat).Should().Be(
                "<PurchaseOrder> holds:\n" +
                "  <Id> Int32\n" +
                "  <Customer> String\n" +
                "  <Placed> DateOnly\n" +
                "  <ShipTo> Address\n" +
                "  <Line> List`1");
        }

        [TestMethod]
        public void Sample33_SourceGenerationModes_NilOrder()
        {
            using var body = new MemoryStream();

            var act = () => SourceGenerationModes.Run(SampleArtifacts.GetPath("orders/nil-order.xml"), body);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
            body.Length.Should().Be(0);
        }

        [TestMethod]
        public void Sample33_SourceGenerationModes_SerializationContextCannotRead()
        {
            using var body = new MemoryStream();
            SourceGenerationModes.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), body);

            var act = () => XmlSerializer.Deserialize(body.ToArray(), PackingSlipXmlContext.Default.PackingSlip);

            act.Should().ThrowExactly<System.InvalidOperationException>().Which.Message.Should().Be(
                "The type info for 'CloudNimble.XmlEssentials.Samples.Models.Fulfillment.PackingSlip' was generated in XmlSourceGenerationMode.Serialization, " +
                "which provides no property metadata. It can only write a type that has a write fast path, with the options it was compiled for. " +
                "Use XmlSourceGenerationMode.Default or XmlSourceGenerationMode.Metadata.");
        }

        [TestMethod]
        public async Task Sample34_NativeAot()
        {
            await using FileStream request = File.OpenRead(SampleArtifacts.GetPath("orders/purchase-order.xml"));
            using var response = new MemoryStream();

            await NativeAot.Run(request, response);

            Encoding.UTF8.GetString(response.ToArray()).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><OrderAcknowledgement><OrderId>1042</OrderId><Lines>6</Lines><Total>1465.28</Total></OrderAcknowledgement>");
        }

        [TestMethod]
        public async Task Sample34_NativeAot_NilOrder()
        {
            await using FileStream request = File.OpenRead(SampleArtifacts.GetPath("orders/nil-order.xml"));
            using var response = new MemoryStream();

            var act = () => NativeAot.Run(request, response);

            (await act.Should().ThrowExactlyAsync<InvalidDataException>()).Which.Message.Should().Be("The request holds a nil order.");
            response.Length.Should().Be(0);
        }

        [TestMethod]
        public void Sample35_CustomConverters()
        {
            SampleOutput.Capture(output => CustomConverters.Run(SampleArtifacts.GetPath("billing/supplier-invoice.xml"), output)).Should().Be(
                "NW-88213 from Northwind Electronics: 4812.50 USD, due 2026-04-19");
        }

        [TestMethod]
        public void Sample35_CustomConverters_IsoDate()
        {
            var act = () => CustomConverters.Run(SampleArtifacts.GetPath("billing/supplier-invoice-iso-date.xml"), TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'2026-04-26' is not a date in the form yyyyMMdd.");
        }

        [TestMethod]
        public void Sample35_CustomConverters_RegisterOnType()
        {
            SampleOutput.Capture(output => CustomConverters.RegisterOnType(SampleArtifacts.GetPath("shipping/warehouses.xml"), output)).Should().Be(
                "SEA-1: 47.5806, -122.3343\n" +
                "SEA-2: 47.3809, -122.2348\n" +
                "PDX-1: 45.5898, -122.5951\n" +
                "SFO-1: 37.7272, -122.3913\n" +
                "DEN-1: 39.7392, -104.9903");
        }

        [TestMethod]
        public void Sample35_CustomConverters_UseFactory()
        {
            SampleOutput.Capture(output => CustomConverters.UseFactory(SampleArtifacts.GetPath("shipping/tracking-1042.xml"), output)).Should().Be(
                "Order 1042: ReadyToShip, Rush");
        }

        [TestMethod]
        public void Sample35_CustomConverters_UseFactory_UnknownStatus()
        {
            var act = () => CustomConverters.UseFactory(SampleArtifacts.GetPath("shipping/tracking-unknown-status.xml"), TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'held-at-customs' is not a value of OrderStatus.");
        }

        [TestMethod]
        public void Sample35_CustomConverters_UseWithSourceGeneration()
        {
            SampleOutput.Capture(output => CustomConverters.UseWithSourceGeneration(SampleArtifacts.GetPath("billing/supplier-invoice.xml"), output)).Should().Be(
                "NW-88213 from Northwind Electronics: 4812.50 USD, due 2026-04-19");
        }

        [TestMethod]
        public void Sample35_CustomConverters_UseWithSourceGeneration_IsoDate()
        {
            var act = () => CustomConverters.UseWithSourceGeneration(SampleArtifacts.GetPath("billing/supplier-invoice-iso-date.xml"), TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'2026-04-26' is not a date in the form yyyyMMdd.");
        }

        [TestMethod]
        public void Sample35_CustomConverters_CorrectInvoice()
        {
            using var folder = new SampleFolder();

            CustomConverters.CorrectInvoice(SampleArtifacts.GetPath("billing/supplier-invoice.xml"), 4750.00m, folder.GetPath("NW-88213.xml"));

            folder.ReadAllText("NW-88213.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Invoice Issued=\"20260320\">\n" +
                "  <Number>NW-88213</Number>\n" +
                "  <Supplier>Northwind Electronics</Supplier>\n" +
                "  <Due>20260419</Due>\n" +
                "  <Total>4750.00 USD</Total>\n" +
                "</Invoice>");
            SampleOutput.Capture(output => CustomConverters.Run(folder.GetPath("NW-88213.xml"), output)).Should().Be(
                "NW-88213 from Northwind Electronics: 4750.00 USD, due 2026-04-19");
        }

        [TestMethod]
        public void Sample35_CustomConverters_CorrectInvoice_IsoDate()
        {
            using var folder = new SampleFolder();

            var act = () => CustomConverters.CorrectInvoice(SampleArtifacts.GetPath("billing/supplier-invoice-iso-date.xml"), 4750.00m, folder.GetPath("NW-88213.xml"));

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'2026-04-26' is not a date in the form yyyyMMdd.");
            File.Exists(folder.GetPath("NW-88213.xml")).Should().BeFalse("no correction is written for an invoice that couldn't be read");
        }

        [TestMethod]
        public void Sample35_CustomConverters_RegisterSite()
        {
            using var folder = new SampleFolder();

            CustomConverters.RegisterSite("LAX-1", new Advanced.GeoPoint(33.9416, -118.4085), folder.GetPath("LAX-1.xml"));

            folder.ReadAllText("LAX-1.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Warehouse>\n" +
                "  <Name>LAX-1</Name>\n" +
                "  <Location>\n" +
                "    <Lat>33.9416</Lat>\n" +
                "    <Lon>-118.4085</Lon>\n" +
                "  </Location>\n" +
                "</Warehouse>");
        }

        [TestMethod]
        public void Sample35_CustomConverters_SendStatusUpdate()
        {
            using var folder = new SampleFolder();

            CustomConverters.SendStatusUpdate(1043, Advanced.OrderStatus.ReadyToShip, Advanced.Priority.Rush, folder.GetPath("tracking-1043.xml"));

            folder.ReadAllText("tracking-1043.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<OrderTracking>\n" +
                "  <OrderId>1043</OrderId>\n" +
                "  <Status>ready-to-ship</Status>\n" +
                "  <Priority>rush</Priority>\n" +
                "</OrderTracking>");
            SampleOutput.Capture(output => CustomConverters.UseFactory(folder.GetPath("tracking-1043.xml"), output)).Should().Be(
                "Order 1043: ReadyToShip, Rush");
        }

        [TestMethod]
        public void Sample36_GenerateTypesFromXsd()
        {
            SampleOutput.Capture(output => GenerateTypesFromXsd.Run(SampleArtifacts.GetPath("catalog/supplier-catalog.xml"), output)).Should().Be(
                "Catalog of 2026-03-01\n" +
                "  KB-101 Wireless keyboard: 49.95, InStock, 0.62 kg, from Contoso Peripherals\n" +
                "  MS-220 Ergonomic mouse: 34.50, InStock, 0.14 kg, from Contoso Peripherals\n" +
                "  MN-270 27-inch monitor: 289.00, BackOrder, 5.9 kg, from Fabrikam Displays\n" +
                "  DK-310 USB-C dock: 129.99, InStock, weight unknown, from Litware Hardware\n" +
                "  HS-115 Noise-cancelling headset: 79.00, InStock, 0.25 kg, from Litware Hardware");
        }

        [TestMethod]
        public void Sample36_GenerateTypesFromXsd_WriteCatalog()
        {
            using var folder = new SampleFolder();

            GenerateTypesFromXsd.WriteCatalog(folder.GetPath("catalog.xml"));

            folder.ReadAllText("catalog.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><Catalog xmlns=\"urn:example:catalog\" published=\"2026-03-15\">" +
                "<Product sku=\"WC-080\"><Name>1080p webcam</Name><Price>59.95</Price><Availability>InStock</Availability><Weight>0.16</Weight>" +
                "<Supplier><Name>Contoso Peripherals</Name><Country>US</Country></Supplier></Product>" +
                "<Product sku=\"CB-012\"><Name>USB-C cable, 1 m</Name><Price>12.50</Price><Availability>BackOrder</Availability>" +
                "<Weight xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>" +
                "<Supplier><Name>Litware Hardware</Name><Country>TW</Country></Supplier></Product></Catalog>");
        }

        #endregion

    }

}
