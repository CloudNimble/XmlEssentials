using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 37 to 39 on the artifacts and compares what each prints or writes with the output the supported types,
    /// conformance, security, and thread safety guides show.
    /// </summary>
    [TestClass]
    public class ReferenceSampleTests
    {

        #region Public Methods

        [TestMethod]
        public void Sample37_SupportedTypes()
        {
            SampleOutput.Capture(output => SupportedTypes.Run(SampleArtifacts.GetPath("shipping/manifest-legacy.xml"), output)).Should().Be(
                "Manifest 0f8fad5b-d9cb-469f-a165-70867728950e\n" +
                "  Shipped 2026-03-14 09:30:00Z (Utc), 01:30:00 in transit\n" +
                "  3 parcels, 12.5 kg, declared 1465.28, insured: True\n" +
                "  Status Delivered, options Express, Insured\n" +
                "  Signature 0102030405060708090A\n" +
                "  Tracking https://track.contoso.example/CF-88412-7Q?lang=en&view=full");
        }

        [TestMethod]
        public void Sample37_SupportedTypes_Exponent()
        {
            var act = () => SupportedTypes.Run(SampleArtifacts.GetPath("shipping/manifest-exponent.xml"), TextWriter.Null);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                "The value is not a valid decimal. Path: /Manifest/DeclaredValue | LineNumber: 10 | BytePositionInLine: 41.");
        }

        [TestMethod]
        public void Sample37_SupportedTypes_WriteManifest()
        {
            using var folder = new SampleFolder();

            SupportedTypes.WriteManifest(folder.GetPath("manifest.xml"));

            folder.ReadAllText("manifest.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<Manifest>\n" +
                "  <Id>0f8fad5b-d9cb-469f-a165-70867728950e</Id>\n" +
                "  <Shipped>2026-03-14T09:30:00Z</Shipped>\n" +
                "  <TransitTime>PT1H30M</TransitTime>\n" +
                "  <Insured>true</Insured>\n" +
                "  <Parcels>3</Parcels>\n" +
                "  <WeightKg>12.5</WeightKg>\n" +
                "  <DeclaredValue>1465.28</DeclaredValue>\n" +
                "  <Status>Delivered</Status>\n" +
                "  <Options>Express Insured</Options>\n" +
                "  <Signature>AQIDBAUGBwgJCg==</Signature>\n" +
                "  <TrackingUrl>https://track.contoso.example/CF-88412-7Q?lang=en&amp;view=full</TrackingUrl>\n" +
                "</Manifest>");
        }

        [TestMethod]
        public void Sample38_XmlConformance()
        {
            SampleOutput.Capture(output => XmlConformance.Run(SampleArtifacts.GetPath("support/ticket-4471.xml"), output)).Should().Be(
                "Ticket 4471 from Contoso Pharmacy\n" +
                "Subject: [Label printer jams    on tray 2]\n" +
                "The printer at the <Seattle> counter jams after 20 labels.\n" +
                "We tried new rolls & a restart.\n" +
                "The screen says “E-17 feed”.");
        }

        [TestMethod]
        public void Sample38_XmlConformance_WriteTicket()
        {
            const string subject = "Printer says \"E-17\"\tagain";
            const string body = "Tray 2 < tray 1 && labels jam ]]> often.\r\nSecond line.";
            using var folder = new SampleFolder();

            XmlConformance.WriteTicket(folder.GetPath("ticket.xml"), subject, body);

            folder.ReadAllText("ticket.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                "<Ticket subject=\"Printer says &quot;E-17&quot;&#x9;again\">" +
                "<Body>Tray 2 &lt; tray 1 &amp;&amp; labels jam ]]&gt; often.&#xD;\nSecond line.</Body></Ticket>");

            using XmlDocument document = XmlDocument.Parse(File.ReadAllBytes(folder.GetPath("ticket.xml")));
            document.RootElement.GetAttribute("subject").GetString().Should().Be(subject, "the writer escaped everything the reader would otherwise normalize");
            document.RootElement.GetChild("Body").GetString().Should().Be(body, "the writer escaped everything the reader would otherwise normalize");
        }

        [TestMethod]
        [DataRow("orders/purchase-order.xml", "Accepted order 1042 from Contoso Pharmacy")]
        [DataRow("orders/purchase-order-with-dtd.xml", "Rejected purchase-order-with-dtd.xml: DTD is not allowed. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 1.")]
        [DataRow("orders/purchase-order-entity-expansion.xml", "Rejected purchase-order-entity-expansion.xml: DTD is not allowed. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 1.")]
        [DataRow("orders/purchase-order-external-entity.xml", "Rejected purchase-order-external-entity.xml: DTD is not allowed. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 1.")]
        [DataRow("orders/purchase-order-deep-nesting.xml", "Rejected purchase-order-deep-nesting.xml: MaxDepth exceeded (8). Path: /PurchaseOrder | LineNumber: 6 | BytePositionInLine: 52.")]
        [DataRow("orders/purchase-order-long-description.xml", "Rejected purchase-order-long-description.xml: MaxTextByteCount exceeded (1024). Path: /PurchaseOrder/Line[0]/Description | LineNumber: 8 | BytePositionInLine: 1421.")]
        [DataRow("orders/purchase-order-large.xml", "Rejected purchase-order-large.xml: MaxDocumentByteCount exceeded (16384).")]
        public void Sample39_SecurityAndThreadSafety(string file, string expected)
        {
            SampleOutput.Capture(output => SecurityAndThreadSafety.Run(SampleArtifacts.GetPath(file), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample39_SecurityAndThreadSafety_NilOrder()
        {
            var act = () => SecurityAndThreadSafety.Run(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The upload holds a nil order.");
        }

        [TestMethod]
        [DataRow("delivery-courier.xml", "Order 1042 goes with Swift Couriers, a CourierCarrier")]
        [DataRow("delivery-unknown-type.xml", "Rejected delivery-unknown-type.xml: Unknown type discriminator 'System.Diagnostics.Process, System'. Path: /Delivery/Carrier | LineNumber: 3 | BytePositionInLine: 112.")]
        public void Sample39_SecurityAndThreadSafety_ReadDelivery(string file, string expected)
        {
            SampleOutput.Capture(output => SecurityAndThreadSafety.ReadDelivery(SampleArtifacts.GetPath($"shipping/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample39_SecurityAndThreadSafety_TotalInParallel()
        {
            string[] paths =
            [
                SampleArtifacts.GetPath("orders/purchase-order.xml"),
                SampleArtifacts.GetPath("orders/purchase-order-partner-v2.xml"),
                SampleArtifacts.GetPath("orders/purchase-order-duplicate-customer.xml"),
                SampleArtifacts.GetPath("orders/purchase-order-large.xml"),
            ];

            SampleOutput.Capture(output => SecurityAndThreadSafety.TotalInParallel(paths, output)).Should().Be(
                "purchase-order.xml: 1465.28\n" +
                "purchase-order-partner-v2.xml: 1053.00\n" +
                "purchase-order-duplicate-customer.xml: 479.60\n" +
                "purchase-order-large.xml: 112635.69\n" +
                "All orders: 115633.57");
        }

        [TestMethod]
        public void Sample39_SecurityAndThreadSafety_TotalInParallel_NilOrder()
        {
            string[] paths =
            [
                SampleArtifacts.GetPath("orders/purchase-order.xml"),
                SampleArtifacts.GetPath("orders/nil-order.xml"),
            ];

            var act = () => SecurityAndThreadSafety.TotalInParallel(paths, TextWriter.Null);

            act.Should().ThrowExactly<AggregateException>().Which.InnerExceptions.Should().ContainSingle()
                .Which.Should().BeOfType<InvalidDataException>().Which.Message.Should().Be("nil-order.xml holds a nil order.");
        }

        #endregion

    }

}
