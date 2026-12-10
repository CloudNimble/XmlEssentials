using System.IO;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 1 to 5 and compares what each returns with the output the documentation shows.
    /// </summary>
    [TestClass]
    public class GettingStartedSampleTests
    {

        #region Public Methods

        [TestMethod]
        public void Sample01_SerializeAndDeserialize()
        {
            SampleOutput.Capture(output => SerializeAndDeserialize.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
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
        public void Sample01_SerializeAndDeserialize_NilOrder()
        {
            var act = () => SerializeAndDeserialize.Run(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample01_SerializeAndDeserialize_Write()
        {
            SampleOutput.Capture(SerializeAndDeserialize.Write).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><PurchaseOrder><Id>1046</Id><Customer>Contoso Pharmacy</Customer><Placed>2026-04-01</Placed>" +
                "<ShipTo><Street>4100 Harbor Way</Street><City>Seattle</City><Region>WA</Region><PostalCode>98134</PostalCode></ShipTo>" +
                "<Line><Sku>CB-005</Sku><Description>HDMI cable, 2 m</Description><Quantity>12</Quantity><UnitPrice>8.75</UnitPrice></Line></PurchaseOrder>");
        }

        [TestMethod]
        public void Sample02_ReadWithUtf8XmlReader()
        {
            SampleOutput.Capture(output => ReadWithUtf8XmlReader.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042\n" +
                "6 lines, total 1465.28");
        }

        [TestMethod]
        public void Sample03_WriteWithUtf8XmlWriter()
        {
            using var folder = new SampleFolder();

            WriteWithUtf8XmlWriter.Run(folder.GetPath("pick-list.xml"));

            folder.ReadAllText("pick-list.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<PickList order=\"1042\">\n" +
                "  <Pick sku=\"MN-270\" bin=\"A-04-2\" quantity=\"2\"/>\n" +
                "  <Pick sku=\"DK-310\" bin=\"B-11-1\" quantity=\"2\"/>\n" +
                "  <Pick sku=\"CB-005\" bin=\"C-02-5\" quantity=\"6\"/>\n" +
                "  <Note>Monitors &amp; docks ship in separate boxes</Note>\n" +
                "</PickList>");
        }

        [TestMethod]
        public void Sample04_QueryWithXmlDocument()
        {
            SampleOutput.Capture(output => QueryWithXmlDocument.Run(SampleArtifacts.GetPath("orders/purchase-order.xml"), output)).Should().Be(
                "Order 1042 ships to Seattle\n" +
                "  KB-101: 4\n" +
                "  MS-220: 4\n" +
                "  MN-270: 2\n" +
                "  DK-310: 2\n" +
                "  HS-115: 3\n" +
                "  CB-005: 6");
        }

        [TestMethod]
        public void Sample05_EditWithXmlNode()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("orders/purchase-order.xml");

            EditWithXmlNode.Run(path);

            string original = File.ReadAllText(SampleArtifacts.GetPath("orders/purchase-order.xml"));
            const string declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n";
            folder.ReadAllText("purchase-order.xml").Should().Be(
                original[declaration.Length..^1].Replace("<PurchaseOrder>\n", "<PurchaseOrder status=\"approved\" approvedBy=\"j.alvarez\">\n"),
                "the node tree keeps every element and the white space between them, and writes the element without the declaration or the line end after it");
        }

        #endregion

    }

}
