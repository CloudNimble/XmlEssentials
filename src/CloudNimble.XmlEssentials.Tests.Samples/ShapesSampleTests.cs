using System;
using System.IO;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 14 to 19 and compares what each returns with the output the documentation shows.
    /// </summary>
    [TestClass]
    public class ShapesSampleTests
    {

        #region Fields

        private const string Declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";
        private const string XsiNil = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";

        #endregion

        #region Public Methods

        [TestMethod]
        public void Sample14_Namespaces()
        {
            SampleOutput.Capture(Namespaces.Run).Should().Be(
                Declaration + "\n" +
                "<Shipment xmlns=\"urn:example:shipping\">\n" +
                "  <Id>1042</Id>\n" +
                "  <Carrier>Contoso Freight</Carrier>\n" +
                "</Shipment>");
        }

        [TestMethod]
        public void Sample14_Namespaces_CompareNames()
        {
            SampleOutput.Capture(output => Namespaces.CompareNames(SampleArtifacts.GetPath("registrations/nil-plan.xml"), output)).Should().Be(
                "b:Invoice\n" +
                "{urn:example:billing}Invoice\n" +
                "Invoice\n" +
                "True\n" +
                "False\n" +
                "1 element marked xsi:nil");
        }

        [TestMethod]
        public void Sample14_Namespaces_ChoosePrefixes()
        {
            SampleOutput.Capture(Namespaces.ChoosePrefixes).Should().Be(
                Declaration + "\n" +
                "<Invoice xmlns=\"urn:example:billing\" xmlns:audit=\"urn:example:audit\" xmlns:ship=\"urn:example:shipping\" number=\"7\" audit:revision=\"2\">\n" +
                "  <Customer>Fabrikam</Customer>\n" +
                "  <ship:Note>Leave at the front desk</ship:Note>\n" +
                "</Invoice>");
        }

        [TestMethod]
        public void Sample14_Namespaces_DeclareOnType()
        {
            SampleOutput.Capture(Namespaces.DeclareOnType).Should().Be(
                "<rss xmlns:itunes=\"http://www.itunes.com/dtds/podcast-1.0.dtd\">\n" +
                "  <itunes:author>Contoso Radio</itunes:author>\n" +
                "  <title>Field Notes</title>\n" +
                "</rss>");
        }

        [TestMethod]
        public void Sample14_Namespaces_DiscoverPrefixes()
        {
            SampleOutput.Capture(output => Namespaces.DiscoverPrefixes(SampleArtifacts.GetPath("billing/invoice-6.xml"), output)).Should().Be(
                "'' is urn:example:billing\n" +
                "'a' is urn:example:audit\n" +
                "'s' is urn:example:shipping\n" +
                "<Invoice xmlns=\"urn:example:billing\" xmlns:a=\"urn:example:audit\" xmlns:s=\"urn:example:shipping\" number=\"7\" a:revision=\"2\">\n" +
                "  <Customer>Fabrikam</Customer>\n" +
                "  <s:Note>Leave at the front desk</s:Note>\n" +
                "</Invoice>");
        }

        [TestMethod]
        public void Sample14_Namespaces_QualifyMembers()
        {
            SampleOutput.Capture(Namespaces.QualifyMembers).Should().Be(
                Declaration + "\n" +
                "<Invoice xmlns=\"urn:example:billing\" number=\"7\" xmlns:ns1=\"urn:example:audit\" ns1:revision=\"2\">\n" +
                "  <Customer>Fabrikam</Customer>\n" +
                "  <Note xmlns=\"urn:example:shipping\">Leave at the front desk</Note>\n" +
                "</Invoice>");
        }

        [TestMethod]
        public void Sample14_Namespaces_PutMemberInNoNamespace()
        {
            SampleOutput.Capture(Namespaces.PutMemberInNoNamespace).Should().Be(
                Declaration + "\n" +
                "<Order xmlns=\"urn:example:orders\">\n" +
                "  <Customer>Fabrikam</Customer>\n" +
                "  <Id xmlns=\"\">7</Id>\n" +
                "</Order>");
        }

        [TestMethod]
        [DataRow("invoice-7.xml", "Invoice 7, revision 2, for Fabrikam: Leave at the front desk")]
        [DataRow("invoice-wrong-namespace.xml", "Rejected invoice-wrong-namespace.xml: The root element is not in namespace 'urn:example:billing'. Path: /Invoice | LineNumber: 3 | BytePositionInLine: 48.")]
        [DataRow("nil-invoice.xml", "Rejected nil-invoice.xml: The invoice is nil.")]
        public void Sample14_Namespaces_ReadPrefixes(string file, string expected)
        {
            SampleOutput.Capture(output => Namespaces.ReadPrefixes(SampleArtifacts.GetPath($"billing/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample14_Namespaces_UseKnownNamespaces()
        {
            SampleOutput.Capture(Namespaces.UseKnownNamespaces).Should().Be(
                "<rss xmlns:atom=\"http://www.w3.org/2005/Atom\" xmlns:content=\"http://purl.org/rss/1.0/modules/content/\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\"" +
                " xmlns:googleplay=\"http://www.google.com/schemas/play-podcasts/1.0\" xmlns:itunes=\"http://www.itunes.com/dtds/podcast-1.0.dtd\" xmlns:media=\"http://search.yahoo.com/mrss/\"" +
                " xmlns:podcast=\"https://podcastindex.org/namespace/1.0\" xmlns:psc=\"http://podlove.org/simple-chapters\" xmlns:sy=\"http://purl.org/rss/1.0/modules/syndication/\">\n" +
                "  <itunes:author>Contoso Radio</itunes:author>\n" +
                "  <title>Field Notes</title>\n" +
                "</rss>");
        }

        [TestMethod]
        public void Sample15_NullAndNil()
        {
            SampleOutput.Capture(NullAndNil.Run).Should().Be(
                Declaration + "\n" +
                "<Contact>\n" +
                "  <Name>Ada</Name>\n" +
                "  <Nickname " + XsiNil + "/>\n" +
                "  <Age " + XsiNil + "/>\n" +
                "</Contact>");
        }

        [TestMethod]
        public void Sample15_NullAndNil_EnumValues()
        {
            SampleOutput.Capture(NullAndNil.EnumValues).Should().Be(
                "<Ticket><Id>311</Id><Priority>High</Priority></Ticket>\n" +
                "<Ticket><Id>311</Id><Priority>2</Priority></Ticket>");
        }

        [TestMethod]
        public void Sample15_NullAndNil_OmitNulls()
        {
            SampleOutput.Capture(NullAndNil.OmitNulls).Should().Be(
                Declaration + "\n" +
                "<Contact>\n" +
                "  <Name>Ada</Name>\n" +
                "</Contact>");
        }

        [TestMethod]
        [DataRow("contacts.xml", "Ada Lovelace: nickname \"Ada\", age 36\nGrace Hopper: nickname null, age 85\nAlan Turing: nickname empty string, age unknown\nKatherine Johnson: nickname null, age unknown")]
        [DataRow("contacts-empty-age.xml", "Rejected contacts-empty-age.xml: The value is not a valid integer. Path: /Contacts/Contact[0]/Age | LineNumber: 6 | BytePositionInLine: 12.")]
        [DataRow("nil-contacts.xml", "Rejected nil-contacts.xml: The contact list is nil.")]
        public void Sample15_NullAndNil_ReadShapes(string file, string expected)
        {
            SampleOutput.Capture(output => NullAndNil.ReadShapes(SampleArtifacts.GetPath($"crm/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample15_NullAndNil_WriteNullRoot()
        {
            SampleOutput.Capture(NullAndNil.WriteNullRoot).Should().Be(
                Declaration + "<Contact " + XsiNil + "/>\n" +
                "True\n" +
                "True");
        }

        [TestMethod]
        public void Sample16_Polymorphism()
        {
            SampleOutput.Capture(output => Polymorphism.Run(SampleArtifacts.GetPath("catalog/media-catalog.xml"), output)).Should().Be(
                "Clean Code: book by Robert C. Martin\n" +
                "The Matrix: 136-minute DVD\n" +
                "Refactoring: book by Martin Fowler\n" +
                "Gift card: other product\n" +
                "Spirited Away: 125-minute DVD\n" +
                "The Pragmatic Programmer: book by David Thomas and Andrew Hunt\n" +
                "Reading lamp: other product");
        }

        [TestMethod]
        public void Sample16_Polymorphism_NilCatalog()
        {
            var act = () => Polymorphism.Run(SampleArtifacts.GetPath("catalog/nil-media-catalog.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil catalog.");
        }

        [TestMethod]
        public void Sample16_Polymorphism_ChooseByElementName()
        {
            SampleOutput.Capture(Polymorphism.ChooseByElementName).Should().Be(
                "<Timeline><note>start</note><pause>5</pause><mark><Title>half</Title></mark><note>end</note></Timeline>");
        }

        [TestMethod]
        public void Sample16_Polymorphism_NameEachValue()
        {
            SampleOutput.Capture(Polymorphism.NameEachValue).Should().Be(
                "<ContactCard><Work>555-0100</Work><Home>555-0199</Home></ContactCard>");
        }

        [TestMethod]
        public void Sample16_Polymorphism_FallBackToAncestor()
        {
            SampleOutput.Capture(Polymorphism.FallBackToAncestor).Should().Be(
                "<Vehicle xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"Truck\"><Make>Northwind</Make><Payload>12000</Payload></Vehicle>\n" +
                "<Vehicle xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"Car\"><Make>Contoso</Make><Doors>2</Doors></Vehicle>\n" +
                "Read as a Car: True. Read as a SportsCar: False.");
        }

        [TestMethod]
        public void Sample16_Polymorphism_IncludeNonPublicMember()
        {
            SampleOutput.Capture(Polymorphism.IncludeNonPublicMember).Should().Be("<Account><Name>Operations</Name><LedgerCode>OPS-17</LedgerCode></Account>");
        }

        [TestMethod]
        public void Sample16_Polymorphism_RejectUnknownType()
        {
            var act = Polymorphism.RejectUnknownType;

            act.Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be(
                "The type 'CloudNimble.XmlEssentials.Samples.Models.Shapes.Ebook' is not a declared derived type of 'CloudNimble.XmlEssentials.Samples.Models.Shapes.Product'.");
        }

        [TestMethod]
        public void Sample16_Polymorphism_SerializeDeclaredType()
        {
            SampleOutput.Capture(Polymorphism.SerializeDeclaredType).Should().Be(
                "<Payment kind=\"card\"><Amount>59.90</Amount><LastFour>4242</LastFour></Payment>\n" +
                "<CardPayment><Amount>59.90</Amount><LastFour>4242</LastFour></CardPayment>\n" +
                "<CardPayment><Amount>59.90</Amount><LastFour>4242</LastFour></CardPayment>");
        }

#if NET11_0_OR_GREATER
        [TestMethod]
        public void Sample16_Polymorphism_InferClosedTypes()
        {
            SampleOutput.Capture(Polymorphism.InferClosedTypes).Should().Be(
                "<Outbox>\n" +
                "  <Messages>\n" +
                "    <EmailNotification>\n" +
                "      <Text>Your order shipped.</Text>\n" +
                "      <Address>ada@example.com</Address>\n" +
                "    </EmailNotification>\n" +
                "    <SmsNotification>\n" +
                "      <Text>Your code is 4242.</Text>\n" +
                "      <Number>+1 555 0100</Number>\n" +
                "    </SmsNotification>\n" +
                "  </Messages>\n" +
                "</Outbox>");
        }
#endif

        [TestMethod]
        [DataRow("card.xml", "Order 1042: paid 1465.28 by card ending 4242")]
        [DataRow("transfer.xml", "Order 1043: paid 499.50 by bank transfer FAB-2026-0315")]
        [DataRow("unpaid.xml", "Order 1044: paid nothing yet")]
        [DataRow("voucher.xml", "Rejected voucher.xml: Unknown type discriminator 'voucher'. Path: /Checkout/Payment | LineNumber: 5 | BytePositionInLine: 27.")]
        [DataRow("nil-checkout.xml", "Rejected nil-checkout.xml: The checkout is nil.")]
        public void Sample16_Polymorphism_UseAttributeDiscriminator(string file, string expected)
        {
            SampleOutput.Capture(output => Polymorphism.UseAttributeDiscriminator(SampleArtifacts.GetPath($"checkout/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample17_PreserveReferences()
        {
            SampleOutput.Capture(output => PreserveReferences.Run(SampleArtifacts.GetPath("org/team.xml"), output)).Should().Be(
                "Adrian King reports to Tyler Stein: True\n" +
                "Noor Haddad reports to Tyler Stein: True\n" +
                "Mateo Silva reports to Tyler Stein: True");
        }

        [TestMethod]
        public void Sample17_PreserveReferences_NilTeam()
        {
            var act = () => PreserveReferences.Run(SampleArtifacts.GetPath("org/nil-team.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil employee.");
        }

        [TestMethod]
        public void Sample17_PreserveReferences_IgnoreCycles()
        {
            SampleOutput.Capture(PreserveReferences.IgnoreCycles).Should().Be(
                Declaration + "\n" +
                "<Employee>\n" +
                "  <Name>Tyler Stein</Name>\n" +
                "  <Manager " + XsiNil + "/>\n" +
                "  <DirectReports>\n" +
                "    <Employee>\n" +
                "      <Name>Adrian King</Name>\n" +
                "      <Manager " + XsiNil + "/>\n" +
                "      <DirectReports/>\n" +
                "    </Employee>\n" +
                "  </DirectReports>\n" +
                "</Employee>");
        }

        [TestMethod]
        public void Sample17_PreserveReferences_ShareOneObject()
        {
            SampleOutput.Capture(PreserveReferences.ShareOneObject).Should().Be(
                "<Project xmlns:ns1=\"urn:CloudNimble.Text.Xml:refs\" ns1:id=\"1\"><Name>Atlas</Name><Owner ns1:id=\"2\"><Name>Dana Birkby</Name><DirectReports/></Owner><Reviewer ns1:ref=\"2\"/></Project>\n" +
                "<Project><Name>Atlas</Name><Owner><Name>Dana Birkby</Name><DirectReports/></Owner><Reviewer><Name>Dana Birkby</Name><DirectReports/></Reviewer></Project>");
        }

        [TestMethod]
        [DataRow("project-atlas.xml", "Atlas: owner and reviewer are one object: True\nDirectory: atlas, dana\n<Project xmlns:ns1=\"urn:CloudNimble.Text.Xml:refs\" ns1:id=\"object-1\"><Name>Atlas</Name><Owner ns1:id=\"object-2\"><Name>Dana Birkby</Name><Manager xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><DirectReports/></Owner><Reviewer ns1:ref=\"object-2\"/></Project>")]
        [DataRow("project-dangling-reference.xml", "Rejected project-dangling-reference.xml: Unknown reference 'kai'. Path: /Project/Reviewer | LineNumber: 8 | BytePositionInLine: 27.")]
        [DataRow("nil-project.xml", "Rejected nil-project.xml: The project is nil.")]
        public void Sample17_PreserveReferences_UseCustomResolver(string file, string expected)
        {
            SampleOutput.Capture(output => PreserveReferences.UseCustomResolver(SampleArtifacts.GetPath($"org/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample17_PreserveReferences_WriteCycleWithoutHandler()
        {
            var act = PreserveReferences.WriteCycleWithoutHandler;

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                "MaxDepth exceeded (64). Path: /Employee/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager/DirectReports/Employee/Manager.");
        }

        [TestMethod]
        public void Sample18_MixedContent()
        {
            SampleOutput.Capture(output => MixedContent.Run(SampleArtifacts.GetPath("help/save-your-work.xml"), output)).Should().Be(
                "Press [Ctrl]+[S] to save. Saved files go to Documents/Contoso.\n" +
                "<Paragraph>Press <Key>Ctrl</Key>+<Key>S</Key> to save. Saved files go to <Path>Documents/Contoso</Path>. <Note>Unsaved changes are kept for 24 hours.</Note></Paragraph>");
        }

        [TestMethod]
        public void Sample18_MixedContent_NilParagraph()
        {
            var act = () => MixedContent.Run(SampleArtifacts.GetPath("help/nil-paragraph.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil paragraph.");
        }

        [TestMethod]
        public void Sample18_MixedContent_KeepUnmappedContent()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("config/editor-settings.xml");

            SampleOutput.Capture(output => MixedContent.KeepUnmappedContent(path, output)).Should().Be(
                "Theme: Dark\n" +
                "Kept attribute: version = 2\n" +
                "Kept attribute: ui:density = compact\n" +
                "Kept element: Telemetry\n" +
                "Kept element: Font");
            folder.ReadAllText("editor-settings.xml").Should().Be(
                Declaration + "\n" +
                "<Settings version=\"2\" xmlns:ui=\"urn:example:ui\" ui:density=\"compact\">\n" +
                "  <Theme>Light</Theme>\n" +
                "  <Telemetry enabled=\"false\"/>\n" +
                "  <ui:Font size=\"14\">Cascadia Code</ui:Font>\n" +
                "</Settings>");
        }

        [TestMethod]
        public void Sample18_MixedContent_KeepUnmappedContent_NothingToKeep()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("config/editor-settings-plain.xml");

            SampleOutput.Capture(output => MixedContent.KeepUnmappedContent(path, output)).Should().Be("Theme: Dark");
            folder.ReadAllText("editor-settings-plain.xml").Should().Be(
                Declaration + "\n" +
                "<Settings>\n" +
                "  <Theme>Light</Theme>\n" +
                "</Settings>");
        }

        [TestMethod]
        public void Sample18_MixedContent_KeepUnmappedContent_NilSettings()
        {
            var act = () => MixedContent.KeepUnmappedContent(SampleArtifacts.GetPath("config/nil-editor-settings.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds nil settings.");
        }

        [TestMethod]
        public void Sample18_MixedContent_WriteCData()
        {
            SampleOutput.Capture(MixedContent.WriteCData).Should().Be(
                "<Script language=\"js\"><![CDATA[if (a < b && b > 0) { run(); }]]></Script>");
        }

        [TestMethod]
        public async Task Sample19_Streaming()
        {
            (await SampleOutput.CaptureAsync(output => Streaming.Run(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"), output))).Should().Be(
                "12:00 boiler-1 is at 85.5 C\n" +
                "12:30 boiler-1 is at 87.25 C\n" +
                "A reading is missing\n" +
                "13:30 boiler-1 is at 86 C\n" +
                "47 readings");
        }

        [TestMethod]
        public async Task Sample19_Streaming_TruncatedExport()
        {
            (await SampleOutput.CaptureAsync(output => Streaming.Run(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"), output))).Should().Be(
                "The export breaks off after 14 readings: Unexpected end of XML. Path: /Reading | LineNumber: 17 | BytePositionInLine: 74.");
        }

        [TestMethod]
        public async Task Sample19_Streaming_Canceled()
        {
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            var act = () => Streaming.Run(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"), TextWriter.Null, cancellation.Token);

            await act.Should().ThrowExactlyAsync<TaskCanceledException>();
        }

        [TestMethod]
        public async Task Sample19_Streaming_WriteSequence()
        {
            using var folder = new SampleFolder();

            await Streaming.WriteSequence(folder.GetPath("readings.xml"));

            folder.ReadAllText("readings.xml").Should().Be(
                Declaration + "<ArrayOfReading>" +
                "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T02:00:00+00:00</Time><Celsius>69.25</Celsius></Reading>" +
                "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T02:30:00+00:00</Time><Celsius>69</Celsius></Reading>" +
                "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T03:00:00+00:00</Time><Celsius>68.75</Celsius></Reading>" +
                "</ArrayOfReading>");
        }

        [TestMethod]
        public async Task Sample19_Streaming_AppendToLog()
        {
            using var folder = new SampleFolder();
            string log = folder.Copy("telemetry/boiler-log.xml");

            (await SampleOutput.CaptureAsync(output => Streaming.AppendToLog(log, output))).Should().Be("The log holds 7 readings");
            folder.ReadAllText("boiler-log.xml").Should().Be(
                File.ReadAllText(SampleArtifacts.GetPath("telemetry/boiler-log.xml")) +
                Declaration + "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T02:00:00+00:00</Time><Celsius>69.25</Celsius></Reading>" +
                Declaration + "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T02:30:00+00:00</Time><Celsius>69</Celsius></Reading>" +
                Declaration + "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T03:00:00+00:00</Time><Celsius>68.75</Celsius></Reading>");
        }

        [TestMethod]
        public async Task Sample19_Streaming_AppendToLog_Interrupted()
        {
            using var folder = new SampleFolder();
            string log = folder.Copy("telemetry/boiler-log-interrupted.xml");

            var act = () => Streaming.AppendToLog(log, TextWriter.Null);

            (await act.Should().ThrowExactlyAsync<XmlException>()).Which.Message.Should().Be("Invalid attribute name. Path: /Reading | LineNumber: 1 | BytePositionInLine: 110.");
        }

        [TestMethod]
        public async Task Sample19_Streaming_ReadRequestBody()
        {
            await using FileStream file = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"));

            (await SampleOutput.CaptureAsync(output => Streaming.ReadRequestBody(PipeReader.Create(file), output))).Should().Be("Received 48 readings");
        }

        [TestMethod]
        public async Task Sample19_Streaming_ReadRequestBody_Disconnected()
        {
            await using FileStream file = File.OpenRead(SampleArtifacts.GetPath("telemetry/boiler-readings-truncated.xml"));

            var act = () => Streaming.ReadRequestBody(PipeReader.Create(file), TextWriter.Null);

            (await act.Should().ThrowExactlyAsync<XmlException>()).Which.Message.Should().Be("Unexpected end of XML. Path: /Reading | LineNumber: 17 | BytePositionInLine: 74.");
        }

        [TestMethod]
        public async Task Sample19_Streaming_Checkpoint()
        {
            using var folder = new SampleFolder();
            string checkpoint = folder.Copy("telemetry/checkpoint.xml");

            (await SampleOutput.CaptureAsync(output => Streaming.Checkpoint(checkpoint, output))).Should().Be("Resuming after 2026-03-14 23:30");
            folder.ReadAllText("checkpoint.xml").Should().Be(
                Declaration + "<Reading><Sensor>boiler-1</Sensor><Time>2026-03-15T02:00:00+00:00</Time><Celsius>69.25</Celsius></Reading>");
        }

        [TestMethod]
        public async Task Sample19_Streaming_Checkpoint_FirstRun()
        {
            using var folder = new SampleFolder();
            string checkpoint = folder.Copy("telemetry/checkpoint-none.xml");

            (await SampleOutput.CaptureAsync(output => Streaming.Checkpoint(checkpoint, output))).Should().Be("First run");
        }

        #endregion

    }

}
