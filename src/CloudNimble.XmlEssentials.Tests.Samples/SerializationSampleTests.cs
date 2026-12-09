using System;
using System.IO;
using CloudNimble.XmlEssentials.Samples;
using CloudNimble.XmlEssentials.Samples.Models.Orders;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Runs samples 6 to 13 and compares what each prints with the output the documentation shows.
    /// </summary>
    [TestClass]
    public class SerializationSampleTests
    {

        #region Public Methods

        [TestMethod]
        public void Sample06_SerializeToXml()
        {
            using var folder = new SampleFolder();

            SerializeToXml.Run(folder.GetPath("purchase-order-1047.xml"));

            folder.ReadAllText("purchase-order-1047.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<PurchaseOrder>\n" +
                "  <Id>1047</Id>\n" +
                "  <Customer>Fabrikam Outfitters</Customer>\n" +
                "  <Placed>2026-03-18</Placed>\n" +
                "  <ShipTo>\n" +
                "    <Street>77 Alder Street</Street>\n" +
                "    <City>Portland</City>\n" +
                "    <Region>OR</Region>\n" +
                "    <PostalCode>97205</PostalCode>\n" +
                "  </ShipTo>\n" +
                "  <Line>\n" +
                "    <Sku>DK-310</Sku>\n" +
                "    <Description>USB-C dock &amp; charger</Description>\n" +
                "    <Quantity>5</Quantity>\n" +
                "    <UnitPrice>129.99</UnitPrice>\n" +
                "  </Line>\n" +
                "  <Line>\n" +
                "    <Sku>CB-005</Sku>\n" +
                "    <Description>HDMI cable, 2 m</Description>\n" +
                "    <Quantity>10</Quantity>\n" +
                "    <UnitPrice>8.75</UnitPrice>\n" +
                "  </Line>\n" +
                "</PurchaseOrder>");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_Declaration()
        {
            SampleOutput.Capture(SerializeToXml.Declaration).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><Address><Street>77 Alder Street</Street><City>Portland</City><Region>OR</Region><PostalCode>97205</PostalCode></Address>\n" +
                "<Address><Street>77 Alder Street</Street><City>Portland</City><Region>OR</Region><PostalCode>97205</PostalCode></Address>\n" +
                "<?xml version=\"1.1\" encoding=\"utf-8\"?><Address><Street>77 Alder Street</Street><City>Portland</City><Region>OR</Region><PostalCode>97205</PostalCode></Address>");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_ToUtf8Bytes()
        {
            SampleOutput.Capture(SerializeToXml.ToUtf8Bytes).Should().Be(
                "262 bytes\n" +
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><OrderStatus xmlns=\"urn:contoso:orders:v1\"><OrderId>1042</OrderId><State>Shipped</State><Carrier>Contoso Freight</Carrier><TrackingNumber>CF-88412-7Q</TrackingNumber><Shipped>2026-03-16T09:42:00+00:00</Shipped></OrderStatus>");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_ToBufferWriter()
        {
            SampleOutput.Capture(SerializeToXml.ToBufferWriter).Should().Be("262 bytes");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_ToWriter()
        {
            using var folder = new SampleFolder();

            SerializeToXml.ToWriter(folder.GetPath("order-status-response.xml"));

            folder.ReadAllText("order-status-response.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\">\n" +
                "  <soap:Body>\n" +
                "    <OrderStatus xmlns=\"urn:contoso:orders:v1\">\n" +
                "      <OrderId>1042</OrderId>\n" +
                "      <State>Shipped</State>\n" +
                "      <Carrier>Contoso Freight</Carrier>\n" +
                "      <TrackingNumber>CF-88412-7Q</TrackingNumber>\n" +
                "      <Shipped>2026-03-16T09:42:00+00:00</Shipped>\n" +
                "    </OrderStatus>\n" +
                "  </soap:Body>\n" +
                "</soap:Envelope>");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_RuntimeType()
        {
            SampleOutput.Capture(SerializeToXml.RuntimeType).Should().Be(
                "<OrderLine><Sku>CB-005</Sku><Description>HDMI cable, 2 m</Description><Quantity>12</Quantity><UnitPrice>8.75</UnitPrice></OrderLine>");
        }

        [TestMethod]
        public void Sample06_SerializeToXml_ToDocument()
        {
            SampleOutput.Capture(SerializeToXml.ToDocument).Should().Be("Address: Portland, OR");
        }

        [TestMethod]
        [DataRow("purchase-order.xml", "Accepted order 1042 from Contoso Pharmacy with 6 lines")]
        [DataRow("purchase-order-mismatched-tag.xml", "Rejected purchase-order-mismatched-tag.xml: End tag does not match start tag. Path: /PurchaseOrder/Line[0]/UnitPrice | LineNumber: 16 | BytePositionInLine: 29.")]
        [DataRow("purchase-order-bad-quantity.xml", "Rejected purchase-order-bad-quantity.xml: The value is not a valid integer. Path: /PurchaseOrder/Line[1]/Quantity | LineNumber: 21 | BytePositionInLine: 29.")]
        [DataRow("invoice-1042.xml", "Rejected invoice-1042.xml: The root element does not match 'PurchaseOrder'. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 10.")]
        [DataRow("purchase-order-with-dtd.xml", "Rejected purchase-order-with-dtd.xml: DTD is not allowed. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 1.")]
        [DataRow("nil-order.xml", "Rejected nil-order.xml: The order is nil.")]
        public void Sample07_DeserializeFromXml(string file, string expected)
        {
            SampleOutput.Capture(output => DeserializeFromXml.Run(SampleArtifacts.GetPath($"orders/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_FromReader()
        {
            SampleOutput.Capture(output => DeserializeFromXml.FromReader(SampleArtifacts.GetPath("telemetry/boiler-readings.xml"), output)).Should().Be(
                "12:00 boiler-1 is at 85.5 C\n" +
                "12:30 boiler-1 is at 87.25 C\n" +
                "13:30 boiler-1 is at 86 C\n" +
                "1 reading missing");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_FromDocument()
        {
            SampleOutput.Capture(output => DeserializeFromXml.FromDocument(SampleArtifacts.GetPath("soap/order-status-response.xml"), output)).Should().Be(
                "Order 1042 is Shipped with Contoso Freight, tracking number CF-88412-7Q");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_FromDocument_NotFound()
        {
            SampleOutput.Capture(output => DeserializeFromXml.FromDocument(SampleArtifacts.GetPath("soap/order-status-not-found.xml"), output)).Should().Be(
                "The service has no such order.");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_RuntimeType()
        {
            SampleOutput.Capture(output => DeserializeFromXml.RuntimeType(SampleArtifacts.GetPath("orders/invoice-1042.xml"), typeof(Invoice), output)).Should().Be(
                "Invoice { Number = INV-2026-0311, Order = 1042, Issued = 03/16/2026, Due = 04/15/2026, BillTo = Contoso Pharmacy, Amount = 1465.28, Currency = USD }");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_MissingAndUnknown()
        {
            SampleOutput.Capture(output => DeserializeFromXml.MissingAndUnknown(SampleArtifacts.GetPath("orders/purchase-order-partner-v2.xml"), output)).Should().Be(
                "Order 2210 from Wingtip Toys with 2 lines\n" +
                "Placed: 0001-01-01\n" +
                "No address: True");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_MissingAndUnknown_NilOrder()
        {
            var act = () => DeserializeFromXml.MissingAndUnknown(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        [DataRow("purchase-order.xml", "Every element and attribute maps to the type")]
        [DataRow("purchase-order-partner-v2.xml", "Unknown attribute 'schemaVersion'. Path: /PurchaseOrder | LineNumber: 3 | BytePositionInLine: 34.")]
        public void Sample07_DeserializeFromXml_RejectUnknown(string file, string expected)
        {
            SampleOutput.Capture(output => DeserializeFromXml.RejectUnknown(SampleArtifacts.GetPath($"orders/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_NameMatching()
        {
            SampleOutput.Capture(output => DeserializeFromXml.NameMatching(SampleArtifacts.GetPath("orders/purchase-order-legacy-export.xml"), output)).Should().Be(
                "Order 988 from Litware Clinic with 2 lines");
        }

        [TestMethod]
        public void Sample07_DeserializeFromXml_NameMatching_NilOrder()
        {
            var act = () => DeserializeFromXml.NameMatching(SampleArtifacts.GetPath("orders/nil-order.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil order.");
        }

        [TestMethod]
        public void Sample08_CustomizeNames()
        {
            SampleOutput.Capture(output => CustomizeNames.Run(SampleArtifacts.GetPath("catalog/products.xml"), output)).Should().Be(
                "KB-101: Wireless keyboard at 49.95\n" +
                "MS-220: Ergonomic mouse at 34.50\n" +
                "MN-270: 27-inch monitor at 289.00\n" +
                "MN-340: 34-inch curved monitor at 449.00\n" +
                "DK-310: USB-C dock at 129.99\n" +
                "HS-115: Noise-cancelling headset at 79.00\n" +
                "WC-080: 1080p webcam at 59.95\n" +
                "CB-005: HDMI cable, 2 m at 8.75\n" +
                "CB-012: USB-C cable, 1 m at 12.50\n" +
                "LS-020: Laptop stand at 39.00\n" +
                "<product sku=\"KB-101\"><title>Wireless keyboard</title><unit-price>49.95</unit-price></product>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_NilCatalog()
        {
            var act = () => CustomizeNames.Run(SampleArtifacts.GetPath("catalog/nil-catalog.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil catalog.");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_TextContent()
        {
            SampleOutput.Capture(CustomizeNames.TextContent).Should().Be("<Listing><Name>Keyboard</Name><Price Currency=\"USD\">49.95</Price></Listing>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_ElementOrder()
        {
            SampleOutput.Capture(CustomizeNames.ElementOrder).Should().Be("<Address><Street>1 Main St</Street><City>Redmond</City><PostalCode>98052</PostalCode></Address>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_NamingPolicy()
        {
            SampleOutput.Capture(CustomizeNames.NamingPolicy).Should().Be(
                "<warehouse warehouseCode=\"SEA-2\"><streetAddress>400 Dock Rd</streetAddress><loadingDocks>12</loadingDocks></warehouse>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_ElementAndAttributePolicies()
        {
            SampleOutput.Capture(CustomizeNames.ElementAndAttributePolicies).Should().Be("<warehouse warehouse_code=\"SEA-2\"><street-address>400 Dock Rd</street-address><loading-docks>12</loading-docks></warehouse>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_CustomPolicy()
        {
            SampleOutput.Capture(CustomizeNames.CustomPolicy).Should().Be("<warehouse warehousecode=\"SEA-2\"><streetaddress>400 Dock Rd</streetaddress><loadingdocks>12</loadingdocks></warehouse>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_AttributesByDefault()
        {
            SampleOutput.Capture(CustomizeNames.AttributesByDefault).Should().Be("<PurchaseOrder Id=\"1042\" Customer=\"Contoso\" Placed=\"2026-03-14\" Total=\"129.90\"/>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_EnumValues()
        {
            SampleOutput.Capture(CustomizeNames.EnumValues).Should().Be(
                "<parcel><trackingNumber>1Z999</trackingNumber><status>InTransit</status></parcel>\n" +
                "<Parcel><TrackingNumber>1Z999</TrackingNumber><Status>1</Status></Parcel>");
        }

        [TestMethod]
        public void Sample08_CustomizeNames_RenameEnumValues()
        {
            SampleOutput.Capture(CustomizeNames.RenameEnumValues).Should().Be(
                "<ShippingMethod>next-day</ShippingMethod>\n" +
                "NextDay, Standard");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties()
        {
            SampleOutput.Capture(output => IgnoreProperties.Run(SampleArtifacts.GetPath("accounts/signup.xml"), output)).Should().Be(
                "ada <ada@contoso.example>, password read: False\n" +
                "<UserAccount><UserName>ada</UserName><Email>ada@contoso.example</Email></UserAccount>");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties_NilAccount()
        {
            var act = () => IgnoreProperties.Run(SampleArtifacts.GetPath("accounts/nil-account.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil account.");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties_Conditions()
        {
            SampleOutput.Capture(IgnoreProperties.Conditions).Should().Be(
                "<UserProfile><DisplayName>Ada</DisplayName><Website xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></UserProfile>\n" +
                "<UserProfile><DisplayName>Ada</DisplayName><Bio>Mathematician</Bio><SignInCount>3</SignInCount><Website>https://contoso.example</Website></UserProfile>");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties_DefaultCondition()
        {
            SampleOutput.Capture(IgnoreProperties.DefaultCondition).Should().Be(
                "<PurchaseOrder><Id>1042</Id><Customer xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Placed>0001-01-01</Placed><Total>0</Total></PurchaseOrder>\n" +
                "<PurchaseOrder><Id>1042</Id><Placed>0001-01-01</Placed><Total>0</Total></PurchaseOrder>\n" +
                "<PurchaseOrder><Id>1042</Id></PurchaseOrder>");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties_ReadOnlyProperties()
        {
            SampleOutput.Capture(IgnoreProperties.ReadOnlyProperties).Should().Be(
                "<Rectangle><Width>4</Width><Height>3</Height><Area>12</Area></Rectangle>\n" +
                "<Rectangle><Width>4</Width><Height>3</Height></Rectangle>");
        }

        [TestMethod]
        public void Sample09_IgnoreProperties_Fields()
        {
            SampleOutput.Capture(IgnoreProperties.Fields).Should().Be(
                "<Coordinates/>\n" +
                "<Coordinates><Datum>WGS84</Datum><Latitude>47.5</Latitude><Longitude>-122.25</Longitude></Coordinates>\n" +
                "<Coordinates><Latitude>47.5</Latitude><Longitude>-122.25</Longitude></Coordinates>");
        }

        [TestMethod]
        [DataRow("complete.xml", "'ada@contoso.example' chose pro")]
        [DataRow("missing-email.xml", "Rejected missing-email.xml: The required member 'Email' is missing. Path: /Registration | LineNumber: 5 | BytePositionInLine: 16.")]
        [DataRow("missing-plan.xml", "Rejected missing-plan.xml: The required member 'Plan' is missing. Path: /Registration | LineNumber: 4 | BytePositionInLine: 16.")]
        [DataRow("nil-plan.xml", "'grace@fabrikam.example' chose no plan")]
        [DataRow("nil-email.xml", "Rejected nil-email.xml: The member 'Email' cannot be nil. Path: /Registration/Email | LineNumber: 3 | BytePositionInLine: 27.")]
        [DataRow("empty-email.xml", "'' chose pro")]
        [DataRow("with-coupon.xml", "'ada@contoso.example' chose pro")]
        [DataRow("from-web.xml", "'ada@contoso.example' chose pro")]
        [DataRow("nil-registration.xml", "Rejected nil-registration.xml: The registration is nil.")]
        public void Sample10_RequiredProperties(string file, string expected)
        {
            SampleOutput.Capture(output => RequiredProperties.Run(SampleArtifacts.GetPath($"registrations/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("spring.xml", "SPRING: 10% off")]
        [DataRow("missing-code.xml", "Rejected missing-code.xml: The required constructor parameter 'Code' is missing. Path: /Coupon | LineNumber: 4 | BytePositionInLine: 10.")]
        [DataRow("nil-coupon.xml", "Rejected nil-coupon.xml: The coupon is nil.")]
        public void Sample10_RequiredProperties_ConstructorParameters(string file, string expected)
        {
            SampleOutput.Capture(output => RequiredProperties.ConstructorParameters(SampleArtifacts.GetPath($"coupons/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample10_RequiredProperties_MissingParametersAllowed()
        {
            SampleOutput.Capture(output => RequiredProperties.MissingParametersAllowed(SampleArtifacts.GetPath("coupons/missing-code.xml"), output)).Should().Be(
                "Code is null: True, 25% off");
        }

        [TestMethod]
        public void Sample10_RequiredProperties_MissingParametersAllowed_NilCoupon()
        {
            var act = () => RequiredProperties.MissingParametersAllowed(SampleArtifacts.GetPath("coupons/nil-coupon.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil coupon.");
        }

        [TestMethod]
        [DataRow("complete.xml", "Accepted complete.xml")]
        [DataRow("with-coupon.xml", "Rejected with-coupon.xml: Unknown element 'Coupon'. Path: /Registration | LineNumber: 5 | BytePositionInLine: 11.")]
        [DataRow("from-web.xml", "Rejected from-web.xml: Unknown attribute 'source'. Path: /Registration | LineNumber: 2 | BytePositionInLine: 28.")]
        public void Sample10_RequiredProperties_UnmappedMembers(string file, string expected)
        {
            SampleOutput.Capture(output => RequiredProperties.UnmappedMembers(SampleArtifacts.GetPath($"registrations/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample11_ImmutableTypes()
        {
            SampleOutput.Capture(output => ImmutableTypes.Run(SampleArtifacts.GetPath("config/setpoint.xml"), output)).Should().Be(
                "Temperature { Degrees = 21.5, Unit = C }");
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_ParameterizedConstructor()
        {
            SampleOutput.Capture(output => ImmutableTypes.ParameterizedConstructor(SampleArtifacts.GetPath("telemetry/voltage.xml"), output)).Should().Be("Voltage = 230");
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_ParameterizedConstructor_NilMeasurement()
        {
            var act = () => ImmutableTypes.ParameterizedConstructor(SampleArtifacts.GetPath("telemetry/nil-measurement.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil measurement.");
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_ChosenConstructor()
        {
            SampleOutput.Capture(output => ImmutableTypes.ChosenConstructor(SampleArtifacts.GetPath("maintenance/window.xml"), output)).Should().Be(
                "Closed from 2026-03-09 to 2026-03-15");
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_ChosenConstructor_NilWindow()
        {
            var act = () => ImmutableTypes.ChosenConstructor(SampleArtifacts.GetPath("maintenance/nil-window.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil date range.");
        }

        [TestMethod]
        [DataRow("connection.xml", "db.contoso.example:6432")]
        [DataRow("connection-default-port.xml", "db.contoso.example:5432")]
        public void Sample11_ImmutableTypes_InitOnlyProperties(string file, string expected)
        {
            SampleOutput.Capture(output => ImmutableTypes.InitOnlyProperties(SampleArtifacts.GetPath($"config/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_InitOnlyProperties_NilSettings()
        {
            var act = () => ImmutableTypes.InitOnlyProperties(SampleArtifacts.GetPath("config/nil-connection.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds nil settings.");
        }

        [TestMethod]
        public void Sample11_ImmutableTypes_Structs()
        {
            SampleOutput.Capture(output => ImmutableTypes.Structs(SampleArtifacts.GetPath("config/office-location.xml"), output)).Should().Be(
                "GeoPoint { Latitude = 47.6062, Longitude = -122.3321 }");
        }

        [TestMethod]
        public void Sample12_SerializeCollections()
        {
            SampleOutput.Capture(output => SerializeCollections.Run(SampleArtifacts.GetPath("feeds/release-notes.rss"), output)).Should().Be(
                "Contoso Inventory release notes: 12 releases, 5 of them fixes\n" +
                "  4.2.0: Barcode scanning on Android\n" +
                "  4.1.3: Fixes rounding in stock valuation\n" +
                "  4.1.2: Faster warehouse search");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_NilFeed()
        {
            var act = () => SerializeCollections.Run(SampleArtifacts.GetPath("feeds/nil-feed.rss"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds a nil feed.");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_Wrapped()
        {
            SampleOutput.Capture(SerializeCollections.Wrapped).Should().Be(
                "<Album>\n" +
                "  <Title>Kind of Blue</Title>\n" +
                "  <Tracks>\n" +
                "    <Track>So What</Track>\n" +
                "    <Track>Freddie Freeloader</Track>\n" +
                "  </Tracks>\n" +
                "</Album>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_ItemNames()
        {
            SampleOutput.Capture(SerializeCollections.ItemNames).Should().Be(
                "<NewsFeed>\n" +
                "  <Title>Releases</Title>\n" +
                "  <Entry>1.0.0 is out</Entry>\n" +
                "  <Entry>1.0.1 fixes a typo</Entry>\n" +
                "</NewsFeed>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_DefaultItemName()
        {
            SampleOutput.Capture(SerializeCollections.DefaultItemName).Should().Be("<Scoreboard><Player>Ada</Player><Scores><int>90</int><int>85</int></Scores></Scoreboard>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_EmptyAndNull()
        {
            SampleOutput.Capture(SerializeCollections.EmptyAndNull).Should().Be(
                "<Playlist><Name>Empty</Name></Playlist>\n" +
                "<Album><Title>Empty</Title><Tracks/></Album>\n" +
                "<Album><Title>Null</Title><Tracks xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Album>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_Dictionaries()
        {
            using var folder = new SampleFolder();
            string path = folder.Copy("config/appsettings.xml");

            SampleOutput.Capture(output => SerializeCollections.Dictionaries(path, output)).Should().Be(
                "Theme = dark\n" +
                "PageSize = 20\n" +
                "Currency = USD\n" +
                "CheckoutTimeoutSeconds = 900\n" +
                "Support email = help@contoso.example");
            folder.ReadAllText("appsettings.xml").Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<AppSettings>\n" +
                "  <Application>Storefront</Application>\n" +
                "  <Values>\n" +
                "    <Theme>light</Theme>\n" +
                "    <PageSize>20</PageSize>\n" +
                "    <Currency>USD</Currency>\n" +
                "    <CheckoutTimeoutSeconds>900</CheckoutTimeoutSeconds>\n" +
                "    <Key>Support email</Key>\n" +
                "    <Value>help@contoso.example</Value>\n" +
                "  </Values>\n" +
                "</AppSettings>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_Dictionaries_NilSettings()
        {
            var act = () => SerializeCollections.Dictionaries(SampleArtifacts.GetPath("config/nil-appsettings.xml"), TextWriter.Null);

            act.Should().ThrowExactly<InvalidDataException>().Which.Message.Should().Be("The file holds nil settings.");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_DictionaryKeyPolicy()
        {
            SampleOutput.Capture(SerializeCollections.DictionaryKeyPolicy).Should().Be(
                "<AppSettings><Application>Storefront</Application><Values><pageSize>20</pageSize></Values></AppSettings>");
        }

        [TestMethod]
        public void Sample12_SerializeCollections_RootCollections()
        {
            SampleOutput.Capture(SerializeCollections.RootCollections).Should().Be(
                "<ArrayOfInvoiceLine><InvoiceLine><Sku>KB-101</Sku><Quantity>2</Quantity></InvoiceLine><InvoiceLine><Sku>MS-220</Sku><Quantity>1</Quantity></InvoiceLine></ArrayOfInvoiceLine>\n" +
                "<ArrayOfInt><int>1</int><int>2</int><int>3</int></ArrayOfInt>\n" +
                "<DictionaryOfStringInt32><Width>4</Width><Height>3</Height></DictionaryOfStringInt32>");
        }

        [TestMethod]
        public void Sample13_ConfigureOptions()
        {
            SampleOutput.Capture(ConfigureOptions.Run).Should().Be(
                "<invoiceLine><sku>KB-101</sku><quantity>2</quantity></invoiceLine>\n" +
                "<invoiceCustomer><name>Contoso</name><email>ap@contoso.example</email></invoiceCustomer>");
        }

        [TestMethod]
        public void Sample13_ConfigureOptions_BuiltInInstances()
        {
            SampleOutput.Capture(ConfigureOptions.BuiltInInstances).Should().Be(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><InvoiceLine><Sku>KB-101</Sku><Quantity>2</Quantity></InvoiceLine>\n" +
                "<invoiceLine><sku>KB-101</sku><quantity>2</quantity></invoiceLine>\n" +
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><InvoiceLine><Sku>KB-101</Sku><Quantity>2</Quantity></InvoiceLine>");
        }

        [TestMethod]
        [DataRow("purchase-order.xml", "Accepted purchase-order.xml")]
        [DataRow("purchase-order-duplicate-customer.xml", "Rejected purchase-order-duplicate-customer.xml: Duplicate property 'Customer'. Path: /PurchaseOrder | LineNumber: 6 | BytePositionInLine: 13.")]
        [DataRow("purchase-order-partner-v2.xml", "Rejected purchase-order-partner-v2.xml: Comments are not allowed. Path: /PurchaseOrder | LineNumber: 2 | BytePositionInLine: 77.")]
        public void Sample13_ConfigureOptions_StrictDefaults(string file, string expected)
        {
            SampleOutput.Capture(output => ConfigureOptions.StrictDefaults(SampleArtifacts.GetPath($"orders/{file}"), output)).Should().Be(expected);
        }

        [TestMethod]
        public void Sample13_ConfigureOptions_CopyAndChange()
        {
            SampleOutput.Capture(ConfigureOptions.CopyAndChange).Should().Be(
                "<invoiceLine>\n" +
                "  <sku>KB-101</sku>\n" +
                "  <quantity>2</quantity>\n" +
                "</invoiceLine>\n" +
                "Source is read-only: True. Copy is read-only: False.\n" +
                "<invoiceLine><sku>KB-101</sku><quantity>2</quantity></invoiceLine>");
        }

        [TestMethod]
        public void Sample13_ConfigureOptions_ReadOnly()
        {
            SampleOutput.Capture(ConfigureOptions.ReadOnly).Should().Be(
                "Before first use: False\n" +
                "After first use: True\n" +
                "After MakeReadOnly: True");
        }

        [TestMethod]
        public void Sample13_ConfigureOptions_ChangeAfterFirstUse()
        {
            var act = ConfigureOptions.ChangeAfterFirstUse;

            act.Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be("This XmlSerializerOptions instance is read-only.");
        }

        #endregion

    }

}
