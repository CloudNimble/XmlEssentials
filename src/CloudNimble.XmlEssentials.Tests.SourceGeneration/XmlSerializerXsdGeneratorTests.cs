using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// XSD AdditionalFiles generator: POCOs, context, shared emit, and the XSD diagnostics XMLESS8000 to XMLESS9200.
    /// </summary>
    [TestClass]
    public class XmlSerializerXsdGeneratorTests
    {

        #region Fields

        /// <summary>
        /// The namespace of the serialization attributes and types, as symbols print it.
        /// </summary>
        internal const string S = "CloudNimble.Text.Xml.Serialization";

        internal const string OrderSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:order" elementFormDefault="qualified">
              <xs:annotation>
                <xs:documentation>A purchase order.</xs:documentation>
              </xs:annotation>
              <xs:simpleType name="Status">
                <xs:restriction base="xs:string">
                  <xs:enumeration value="Open"/>
                  <xs:enumeration value="Closed"/>
                </xs:restriction>
              </xs:simpleType>
              <xs:element name="Order">
                <xs:complexType>
                  <xs:sequence>
                    <xs:element name="Id" type="xs:string"/>
                    <xs:element name="Status" type="Status"/>
                    <xs:element name="Qty" type="xs:int" nillable="true"/>
                    <xs:element name="Line" maxOccurs="unbounded">
                      <xs:complexType>
                        <xs:sequence>
                          <xs:element name="Sku" type="xs:string"/>
                          <xs:element name="Qty" type="xs:int"/>
                        </xs:sequence>
                      </xs:complexType>
                    </xs:element>
                    <xs:any minOccurs="0"/>
                  </xs:sequence>
                  <xs:attribute name="currency" type="xs:string"/>
                  <xs:anyAttribute/>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void OrderSchema_EmitsPocosContextAndConverters()
        {
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("order.xsd", OrderSchema)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "enum XmlEssentials.Generated.Status",
                "  Open",
                "  Closed",
                "class XmlEssentials.Generated.Order_Line [" + S + ".XmlRootAttribute(\"Line\", Namespace = \"urn:order\")]",
                "  required string Sku [" + S + ".XmlElementAttribute(\"Sku\", IsNullable = false)]",
                "  required int Qty",
                "class XmlEssentials.Generated.Order [" + S + ".XmlRootAttribute(\"Order\", Namespace = \"urn:order\")]",
                "  string? currency [" + S + ".XmlAttributeAttribute(\"currency\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "  required XmlEssentials.Generated.Status Status",
                "  required int? Qty",
                "  required System.Collections.Generic.List<XmlEssentials.Generated.Order_Line> Line",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class XmlEssentials.Generated.OrderXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Status>, " + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Order_Line>, " + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Order>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Status> Status",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Order_Line> Order_Line",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Order> Order");
            compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
        }

        [TestMethod]
        public void OrderSchema_RoundTripsThroughGeneratedContext()
        {
            const string source = """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        var order = new Order
                        {
                            currency = "USD",
                            Id = "A-1",
                            Status = Status.Open,
                            Qty = 2,
                            Line = [new Order_Line { Sku = "sku", Qty = 1 }],
                        };
                        var xml = XmlSerializer.Serialize(order, OrderXmlContext.Default.Order);
                        var read = XmlSerializer.Deserialize(xml, OrderXmlContext.Default.Order);
                        return read!.Id + ":" + read.currency + ":" + read.Qty + ":" + read.Line![0].Sku + ":" + xml;
                    }
                }
                """;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(
                source,
                [new TestAdditionalText("order.xsd", OrderSchema)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            var errors = compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).ToArray();
            errors.Should().BeEmpty(string.Join("\n", errors.Select(d => d.ToString())));
            using var stream = new System.IO.MemoryStream();
            var emit = compilation.Emit(stream);
            emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics.Select(d => d.ToString())));
            stream.Position = 0;
            var loadContext = new System.Runtime.Loader.AssemblyLoadContext("XsdOrder", isCollectible: true);
            var assembly = loadContext.LoadFromStream(stream);
            var result = (string)assembly.GetType("Use")!.GetMethod("Run")!.Invoke(null, null)!;
            result.Should().Be("A-1:USD:2:sku:<?xml version=\"1.0\" encoding=\"utf-8\"?><Order xmlns=\"urn:order\" currency=\"USD\"><Id>A-1</Id><Status>Open</Status><Qty>2</Qty><Line><Sku>sku</Sku><Qty>1</Qty></Line></Order>");
            loadContext.Unload();
        }

        [TestMethod]
        public void IncludeMergesTypesFromAnotherAdditionalFile()
        {
            const string types = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:order" elementFormDefault="qualified">
                  <xs:complexType name="Address">
                    <xs:sequence>
                      <xs:element name="City" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:schema>
                """;
            const string order = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:order" elementFormDefault="qualified">
                  <xs:include schemaLocation="types.xsd"/>
                  <xs:element name="Customer">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Home" type="Address"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("order.xsd", order), new TestAdditionalText("types.xsd", types)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class XmlEssentials.Generated.Customer [" + S + ".XmlRootAttribute(\"Customer\", Namespace = \"urn:order\")]",
                "  required XmlEssentials.Generated.Address Home [" + S + ".XmlElementAttribute(\"Home\", IsNullable = false)]",
                "class XmlEssentials.Generated.Address [" + S + ".XmlRootAttribute(\"Address\", Namespace = \"urn:order\")]",
                "  required string City [" + S + ".XmlElementAttribute(\"City\", IsNullable = false)]",
                "class XmlEssentials.Generated.OrderXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Customer>, " + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Address>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Customer> Customer",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Address> Address",
                "class XmlEssentials.Generated.TypesXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Address>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Address> Address");
        }

        [TestMethod]
        public void SchemaFileWhoseTypesAnotherFileWrote_HasAContextOfItsOwn_AndItsSharedRootIsReported()
        {
            // buyer.xsd and seller.xsd include common.xsd, so one class serves all three files in one namespace.
            // Each file is still a schema of its own and gets a context. Company has one root name, Buyer's.
            const string common = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Party">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Company">
                    <xs:complexContent>
                      <xs:extension base="Party">
                        <xs:sequence>
                          <xs:element name="Vat" type="xs:string"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                </xs:schema>
                """;
            const string buyer = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include schemaLocation="common.xsd"/>
                  <xs:element name="Buyer" type="Company"/>
                </xs:schema>
                """;
            const string seller = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include schemaLocation="common.xsd"/>
                  <xs:element name="Seller" type="Company"/>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("buyer.xsd", buyer), new TestAdditionalText("seller.xsd", seller), new TestAdditionalText("common.xsd", common)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            // The type is in the file seller.xsd includes, and the diagnostic is in that file.
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Warning XMLESS9100: The elements 'Buyer', 'Seller' share the type 'Company', and its class has one root name, 'Buyer'. @ common.xsd(6,3)-(6,17) xs:complexType");
            compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();
            const string G = "XmlEssentials.Generated.";
            var context = "XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Party>, " + S + ".XmlSerializableAttribute<" + G + "Company>]";
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class " + G + "Party [" + S + ".XmlRootAttribute(\"Party\"), " + S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType), " + S + ".XmlDerivedTypeAttribute<" + G + "Company>(\"Company\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Company : Party [" + S + ".XmlRootAttribute(\"Buyer\")]",
                "  required string Vat [" + S + ".XmlElementAttribute(\"Vat\", IsNullable = false)]",
                "class " + G + "BuyerXmlContext : " + context,
                "  " + S + ".XmlTypeInfo<" + G + "Party> Party",
                "  " + S + ".XmlTypeInfo<" + G + "Company> Company",
                "class " + G + "SellerXmlContext : " + context,
                "  " + S + ".XmlTypeInfo<" + G + "Party> Party",
                "  " + S + ".XmlTypeInfo<" + G + "Company> Company",
                "class " + G + "CommonXmlContext : " + context,
                "  " + S + ".XmlTypeInfo<" + G + "Party> Party",
                "  " + S + ".XmlTypeInfo<" + G + "Company> Company");
        }

        [TestMethod]
        public void TwoDefinitionsOfOneTypeName_InSchemaFilesOfOneNamespace_AreReported()
        {
            // Two schema files that do not include each other each define Party, differently. One C# namespace
            // cannot hold both classes; the first is generated and the second is reported.
            const string first = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Party">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="A" type="Party"/>
                </xs:schema>
                """;
            const string second = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Party">
                    <xs:sequence>
                      <xs:element name="Code" type="xs:int"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="B" type="Party"/>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("a.xsd", first), new TestAdditionalText("b.xsd", second)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS9000: The generated C# name 'Party' is used more than once. Rename one of the schema components that produce it. @ b.xsd(1,18)-(1,22) name");
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class XmlEssentials.Generated.Party [" + S + ".XmlRootAttribute(\"A\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class XmlEssentials.Generated.AXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Party>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Party> Party");
        }

        [TestMethod]
        public void TwoDefinitionsOfOneTypeName_ThroughAnInclude_AreReported_AndTheFirstIsGenerated()
        {
            // a.xsd includes b.xsd and both define Party (XML Schema Part 1, 3.17.4: a schema has one component of
            // a name). a.xsd reports it for the schema it makes with b.xsd, and b.xsd, a schema file of its own in
            // the same namespace, reports that its Party is not the class a.xsd wrote.
            const string first = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include schemaLocation="b.xsd"/>
                  <xs:complexType name="Party">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="A" type="Party"/>
                </xs:schema>
                """;
            const string second = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Party">
                    <xs:sequence>
                      <xs:element name="Code" type="xs:int"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("a.xsd", first), new TestAdditionalText("b.xsd", second)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            // Both report the definition in b.xsd, the one that is not generated. For a.xsd the schema it makes with b.xsd
            // defines Party twice, which XML Schema does not allow. b.xsd alone is a valid schema whose class has the name
            // of the class a.xsd wrote.
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8102: The complex type 'Party' is defined more than once. Remove one definition. @ b.xsd(1,18)-(1,22) name",
                "Error XMLESS9000: The generated C# name 'Party' is used more than once. Rename one of the schema components that produce it. @ b.xsd(1,18)-(1,22) name");
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class XmlEssentials.Generated.Party [" + S + ".XmlRootAttribute(\"A\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class XmlEssentials.Generated.AXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Party>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Party> Party");
        }

        [TestMethod]
        public void MissingImport_ReportsXMLESS8000()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:import namespace="urn:other" schemaLocation="missing.xsd"/>
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: The schemaLocation 'missing.xsd' is not an AdditionalFile. Add the schema to AdditionalFiles. @ root.xsd(1,35)-(1,49) schemaLocation");
        }

        [TestMethod]
        public void AbsoluteUriImport_ReportsXMLESS8000()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include schemaLocation="https://example.com/other.xsd"/>
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: The schemaLocation 'https://example.com/other.xsd' is not a local file. Point it at a copy in AdditionalFiles. @ root.xsd(1,14)-(1,28) schemaLocation");
        }

        [TestMethod]
        public void DtdInSchema_ReportsXMLESS8000()
        {
            const string schema = """
                <?xml version="1.0"?>
                <!DOCTYPE schema [
                  <!ENTITY x "y">
                ]>
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            // The keyword of the document type declaration is the place.
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: Schema 'root.xsd' contains a DTD. Remove the DTD. @ root.xsd(1,2)-(1,9) DOCTYPE");
        }

        [TestMethod]
        public void EntityDeclarationOutsideADocumentTypeDeclaration_ReportsXMLESS8000_AtItsKeyword()
        {
            // An entity declaration is part of a DTD wherever it is written, and a file that holds one is refused before
            // it is read. With no document type declaration before it, its keyword is the place.
            AdditionalText[] files = [new TestAdditionalText("root.xsd", "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">\n  <!ENTITY x \"y\">\n</xs:schema>")];
            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: Schema 'root.xsd' contains a DTD. Remove the DTD. @ root.xsd(1,4)-(1,10) ENTITY");
            generated.Should().BeEmpty();
        }

        [TestMethod]
        public void IncludeWithoutSchemaLocation_ReportsXMLESS8000()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include/>
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: The xs:include in 'root.xsd' has no schemaLocation. Set it to the file name of an AdditionalFile. @ root.xsd(1,3)-(1,13) xs:include");
        }

        [TestMethod]
        public void MalformedSchema_ReportsXMLESS8000()
        {
            AdditionalText[] files = [new TestAdditionalText("root.xsd", "not xml")];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: Schema 'root.xsd' is not well-formed: Data at the root level is invalid. Line 1, position 1. Correct the XML. @ root.xsd(0,0)-(0,0) ");
        }

        [TestMethod]
        [DataRow("\n", DisplayName = "line feeds")]
        [DataRow("\r\n", DisplayName = "carriage returns and line feeds")]
        [DataRow("\r", DisplayName = "carriage returns")]
        public void SchemaDiagnostic_PointsAtTheSameCharacters_WhateverTheLineEndingsOfTheFile(string newLine)
        {
            // XML ends a line at a carriage return, a line feed, or both (XML 1.0, 2.11). The line and character are
            // the same for each, and the span covers the name of the attribute in the text whatever the offsets are.
            var text = string.Join(
                newLine,
                "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">",
                "  <xs:element name=\"Root\">",
                "    <xs:complexType>",
                "      <xs:attribute name=\"code\" type=\"xs:integre\"/>",
                "    </xs:complexType>",
                "  </xs:element>",
                "</xs:schema>") + newLine;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", text)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Warning XMLESS8101: The type 'xs:integre' that 'Root' refers to is not a type of XML Schema. Name a built-in type. @ root.xsd(3,32)-(3,36) type");
        }

        [TestMethod]
        [DataRow(0x85, DisplayName = "next line")]
        [DataRow(0x2028, DisplayName = "line separator")]
        [DataRow(0x2029, DisplayName = "paragraph separator")]
        public void SchemaDiagnostic_CountsLinesAsTheEditorDoes_WhenACommentHoldsALineSeparatorXmlDoesNotEndALineAt(int separator)
        {
            // The XML reader counts the comment as one line, and an editor counts it as two. The span covers the
            // element the reader reports, and its line is the one the editor shows it on.
            var text = "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">\n  <!-- a" + (char)separator + "b -->\n  <xs:element type=\"xs:string\"/>\n</xs:schema>";
            AdditionalText[] files = [new TestAdditionalText("root.xsd", text)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Warning XMLESS8101: A global xs:element in 'root.xsd' has no name. Add a name attribute. @ root.xsd(3,3)-(3,13) xs:element");
        }

        [TestMethod]
        public void MalformedSchema_ReportsXMLESS8000_WhereTheReaderStopped()
        {
            // The reader reports the line and position it stopped at, from one. The location is that character,
            // counted from zero, and at the end of a file that ends too soon it is one past the last character.
            AdditionalText[] files =
            [
                new TestAdditionalText("open.xsd", "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">\n  <xs:element name=\"Root\">"),
                new TestAdditionalText("twice.xsd", "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">\r\n  <xs:element name=\"Root\" name=\"Again\"/>\r\n</xs:schema>"),
            ];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: Schema 'open.xsd' is not well-formed: Unexpected end of file has occurred. The following elements are not closed: xs:element, xs:schema. Line 2, position 27. Correct the XML. @ open.xsd(1,26)-(1,26) ",
                "Error XMLESS8000: Schema 'twice.xsd' is not well-formed: 'name' is a duplicate attribute name. Line 2, position 27. Correct the XML. @ twice.xsd(1,26)-(1,26) ");
        }

        [TestMethod]
        [DataRow("", "Schema 'root.xsd' is not well-formed: Root element is missing. Correct the XML.", "(0,0)-(0,0) ", DisplayName = "empty")]
        [DataRow(" \r\n\t", "Schema 'root.xsd' is not well-formed: Root element is missing. Correct the XML.", "(0,0)-(0,0) ", DisplayName = "whitespace")]
        [DataRow("<!-- nothing yet -->", "Schema 'root.xsd' is not well-formed: Root element is missing. Correct the XML.", "(0,0)-(0,0) ", DisplayName = "a comment")]
        [DataRow("<?xml version=\"1.0\" encoding=\"utf-8\"?>", "Schema 'root.xsd' is not well-formed: Root element is missing. Correct the XML.", "(0,0)-(0,0) ", DisplayName = "a declaration")]
        [DataRow("<?editor fold?>", "Schema 'root.xsd' is not well-formed: Root element is missing. Correct the XML.", "(0,0)-(0,0) ", DisplayName = "a processing instruction")]
        [DataRow("<!DOCTYPE schema>", "Schema 'root.xsd' contains a DTD. Remove the DTD.", "(0,2)-(0,9) DOCTYPE", DisplayName = "a document type declaration")]
        [DataRow("<!DOCTYPE", "Schema 'root.xsd' contains a DTD. Remove the DTD.", "(0,2)-(0,9) DOCTYPE", DisplayName = "a document type declaration that is being typed")]
        [DataRow("<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"/><xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"/>", "Schema 'root.xsd' is not well-formed: There are multiple root elements. Line 1, position 58. Correct the XML.","(0,57)-(0,57) ", DisplayName = "a second document element")]
        [DataRow("<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"/>after", "Schema 'root.xsd' is not well-formed: Data at the root level is invalid. Line 1, position 57. Correct the XML.","(0,56)-(0,56) ", DisplayName = "text after the document element")]
        [DataRow("<schema><element name=\"Order\"/></schema>", "Schema 'root.xsd' has the document element 'schema' in no namespace. Make it 'schema' in 'http://www.w3.org/2001/XMLSchema'.", "(0,1)-(0,7) schema", DisplayName = "schema in no namespace")]
        [DataRow("<xs:element xmlns:xs=\"http://www.w3.org/2001/XMLSchema\" name=\"Order\"/>", "Schema 'root.xsd' has the document element 'element' in the namespace 'http://www.w3.org/2001/XMLSchema'. Make it 'schema' in 'http://www.w3.org/2001/XMLSchema'.", "(0,1)-(0,11) xs:element", DisplayName = "an element declaration")]
        [DataRow("<Order xmlns=\"urn:orders\"><Id>1</Id></Order>", "Schema 'root.xsd' has the document element 'Order' in the namespace 'urn:orders'. Make it 'schema' in 'http://www.w3.org/2001/XMLSchema'.", "(0,1)-(0,6) Order", DisplayName = "an instance document")]
        public void FileThatIsNotASchemaDocument_IsReported_AndNothingIsGenerated(string text, string message, string location)
        {
            AdditionalText[] files = [new TestAdditionalText("root.xsd", text)];
            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal("Error XMLESS8000: " + message + " @ root.xsd" + location);
            generated.Should().BeEmpty();
        }

        [TestMethod]
        public void BuiltInSchemaTypes_AreMappedToClrTypes()
        {
            // guid is not a type of XML Schema; WCF and .NET schemas declare it in their own namespace.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:ms="http://microsoft.com/wsdl/types/">
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Flag" type="xs:boolean"/>
                        <xs:element name="Tiny" type="xs:byte"/>
                        <xs:element name="Octet" type="xs:unsignedByte"/>
                        <xs:element name="Small" type="xs:short"/>
                        <xs:element name="Port" type="xs:unsignedShort"/>
                        <xs:element name="Count" type="xs:int"/>
                        <xs:element name="Wide" type="xs:unsignedInt"/>
                        <xs:element name="Huge" type="xs:long"/>
                        <xs:element name="Vast" type="xs:unsignedLong"/>
                        <xs:element name="Ratio" type="xs:double"/>
                        <xs:element name="Rough" type="xs:float"/>
                        <xs:element name="Money" type="xs:decimal"/>
                        <xs:element name="When" type="xs:dateTime"/>
                        <xs:element name="Day" type="xs:date"/>
                        <xs:element name="Clock" type="xs:time"/>
                        <xs:element name="Span" type="xs:duration"/>
                        <xs:element name="Blob" type="xs:base64Binary"/>
                        <xs:element name="Link" type="xs:anyURI"/>
                        <xs:element name="Id" type="ms:guid"/>
                        <xs:element name="Label" type="xs:token"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("types.xsd", schema)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class XmlEssentials.Generated.Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required bool Flag",
                "  required sbyte Tiny",
                "  required byte Octet",
                "  required short Small",
                "  required ushort Port",
                "  required int Count",
                "  required uint Wide",
                "  required long Huge",
                "  required ulong Vast",
                "  required double Ratio",
                "  required float Rough",
                "  required decimal Money",
                "  required System.DateTime When",
                "  required System.DateOnly Day",
                "  required System.TimeOnly Clock",
                "  required System.TimeSpan Span",
                "  required byte[] Blob [" + S + ".XmlElementAttribute(\"Blob\", IsNullable = false)]",
                "  required System.Uri Link [" + S + ".XmlElementAttribute(\"Link\", IsNullable = false)]",
                "  required System.Guid Id",
                "  required string Label [" + S + ".XmlElementAttribute(\"Label\", IsNullable = false)]",
                "class XmlEssentials.Generated.TypesXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Pack>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Pack> Pack");
        }

        [TestMethod]
        public void SimpleTypes_HaveTheClrTypeOfWhatTheyRestrict_AndAListOrAUnionIsText()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Percent">
                    <xs:restriction>
                      <xs:simpleType>
                        <xs:restriction base="xs:int">
                          <xs:minInclusive value="0"/>
                        </xs:restriction>
                      </xs:simpleType>
                      <xs:maxInclusive value="100"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:simpleType name="Sizes">
                    <xs:list itemType="xs:int"/>
                  </xs:simpleType>
                  <xs:simpleType name="Width">
                    <xs:union memberTypes="xs:int xs:string"/>
                  </xs:simpleType>
                  <xs:element name="Box">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Fill" type="Percent"/>
                        <xs:element name="Sizes" type="Sizes"/>
                        <xs:element name="Width" type="Width"/>
                      </xs:sequence>
                      <xs:attribute name="opacity">
                        <xs:simpleType>
                          <xs:restriction base="xs:decimal">
                            <xs:maxInclusive value="1"/>
                          </xs:restriction>
                        </xs:simpleType>
                      </xs:attribute>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "box.xsd");
            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class XmlEssentials.Generated.Box [" + S + ".XmlRootAttribute(\"Box\")]",
                "  decimal? opacity [" + S + ".XmlAttributeAttribute(\"opacity\")]",
                "  required int Fill",
                "  required string Sizes [" + S + ".XmlElementAttribute(\"Sizes\", IsNullable = false)]",
                "  required string Width [" + S + ".XmlElementAttribute(\"Width\", IsNullable = false)]",
                "class XmlEssentials.Generated.BoxXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Box>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Box> Box");
        }

        [TestMethod]
        public void DefaultValues_AreTheInitialValuesOfTheMembers()
        {
            // A default applies to an element that is present and empty, so only an element that must be present
            // starts with it. An attribute that is left out has its default.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Level">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="low"/>
                      <xs:enumeration value="high"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Flag" type="xs:boolean" default="1"/>
                        <xs:element name="Tiny" type="xs:byte" default="-128"/>
                        <xs:element name="Octet" type="xs:unsignedByte" default=" 255 "/>
                        <xs:element name="Wide" type="xs:unsignedInt" default="+4294967295"/>
                        <xs:element name="Vast" type="xs:unsignedLong" default="18446744073709551615"/>
                        <xs:element name="Huge" type="xs:long" default="-9223372036854775808"/>
                        <xs:element name="Ratio" type="xs:double" default="NaN"/>
                        <xs:element name="Third" type="xs:double" default="0.1e1"/>
                        <xs:element name="High" type="xs:float" default="INF"/>
                        <xs:element name="Low" type="xs:float" default="-INF"/>
                        <xs:element name="Rough" type="xs:float" default="1.5E2"/>
                        <xs:element name="Money" type="xs:decimal" default="-.50"/>
                        <xs:element name="Text" type="xs:string" default=" a &quot;b&quot; "/>
                        <xs:element name="Level" type="Level" default="high"/>
                      </xs:sequence>
                      <xs:attribute name="unit" type="xs:string" default="mm"/>
                      <xs:attribute name="scale" type="xs:int" default="2"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            // The elements are required, so the initial values show through a constructor that sets them all.
            XmlSerializerXsdMappingTests.Execute(schema, "pack.xsd", """
                using System.Diagnostics.CodeAnalysis;
                using System.Globalization;
                using XmlEssentials.Generated;

                namespace XmlEssentials.Generated
                {
                    public partial class Pack
                    {
                        public Pack()
                        {
                        }

                        [SetsRequiredMembers]
                        public Pack(bool initial)
                        {
                        }
                    }
                }

                public static class Use
                {
                    public static string Run()
                    {
                        var pack = new Pack(true);
                        return string.Join("|",
                            pack.Flag, pack.Tiny, pack.Octet, pack.Wide, pack.Vast, pack.Huge,
                            double.IsNaN(pack.Ratio), pack.Third.ToString(CultureInfo.InvariantCulture),
                            float.IsPositiveInfinity(pack.High), float.IsNegativeInfinity(pack.Low), pack.Rough.ToString(CultureInfo.InvariantCulture),
                            pack.Money.ToString(CultureInfo.InvariantCulture), "[" + pack.Text + "]", pack.Level, pack.unit, pack.scale);
                    }
                }
                """).Should().Be("True|-128|255|4294967295|18446744073709551615|-9223372036854775808|True|1|True|True|150|-0.50|[ a \"b\" ]|high|mm|2");
        }

        [TestMethod]
        public void DefaultValuesThatAreNotOfTheType_AreNotApplied_AndAreReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Flag" type="xs:boolean" default="yes"/>
                        <xs:element name="Tiny" type="xs:byte" default="128"/>
                        <xs:element name="Small" type="xs:short" default="40000"/>
                        <xs:element name="Count" type="xs:int" default="2147483648"/>
                        <xs:element name="Octet" type="xs:unsignedByte" default="256"/>
                        <xs:element name="Port" type="xs:unsignedShort" default="65536"/>
                        <xs:element name="Wide" type="xs:unsignedInt" default="4294967296"/>
                        <xs:element name="Ratio" type="xs:double" default="nan"/>
                        <xs:element name="Rough" type="xs:float" default="3.5E38x"/>
                        <xs:element name="Money" type="xs:decimal" default="1e3"/>
                        <xs:element name="When" type="xs:dateTime" default="2024-01-01T00:00:00Z"/>
                        <xs:element name="Spare" type="xs:int" minOccurs="0" default="7"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (_, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pack.xsd");
            diagnostics.Should().Equal(
                "Info XMLESS9200: The default value 'yes' of 'Flag' is not applied to the generated member. @ pack.xsd(4,50)-(4,57) default",
                "Info XMLESS9200: The default value '128' of 'Tiny' is not applied to the generated member. @ pack.xsd(5,47)-(5,54) default",
                "Info XMLESS9200: The default value '40000' of 'Small' is not applied to the generated member. @ pack.xsd(6,49)-(6,56) default",
                "Info XMLESS9200: The default value '2147483648' of 'Count' is not applied to the generated member. @ pack.xsd(7,47)-(7,54) default",
                "Info XMLESS9200: The default value '256' of 'Octet' is not applied to the generated member. @ pack.xsd(8,56)-(8,63) default",
                "Info XMLESS9200: The default value '65536' of 'Port' is not applied to the generated member. @ pack.xsd(9,56)-(9,63) default",
                "Info XMLESS9200: The default value '4294967296' of 'Wide' is not applied to the generated member. @ pack.xsd(10,54)-(10,61) default",
                "Info XMLESS9200: The default value 'nan' of 'Ratio' is not applied to the generated member. @ pack.xsd(11,50)-(11,57) default",
                "Info XMLESS9200: The default value '3.5E38x' of 'Rough' is not applied to the generated member. @ pack.xsd(12,49)-(12,56) default",
                "Info XMLESS9200: The default value '1e3' of 'Money' is not applied to the generated member. @ pack.xsd(13,51)-(13,58) default",
                "Info XMLESS9200: The default value '2024-01-01T00:00:00Z' of 'When' is not applied to the generated member. @ pack.xsd(14,51)-(14,58) default",
                "Info XMLESS9200: The default value '7' of 'Spare' is not applied to the generated member. @ pack.xsd(15,61)-(15,68) default");
        }

        [TestMethod]
        public void DefaultsOfTypesWithNoCSharpConstant_AreNotApplied_AndAreReported()
        {
            // A date, a time, a duration, a GUID, a URI and binary data have no C# constant, and 'medium' is no
            // value of the enumeration.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:ms="http://microsoft.com/wsdl/types/">
                  <xs:simpleType name="Level">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="low"/>
                      <xs:enumeration value="high"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Day" type="xs:date" default="2024-01-01"/>
                        <xs:element name="Clock" type="xs:time" default="12:00:00"/>
                        <xs:element name="Span" type="xs:duration" default="PT1H"/>
                        <xs:element name="Id" type="ms:guid" default="00000000-0000-0000-0000-000000000001"/>
                        <xs:element name="Link" type="xs:anyURI" default="http://example.com/"/>
                        <xs:element name="Blob" type="xs:base64Binary" default="AA=="/>
                        <xs:element name="Level" type="Level" default="medium"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (_, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pack.xsd");
            diagnostics.Should().Equal(
                "Info XMLESS9200: The default value '2024-01-01' of 'Day' is not applied to the generated member. @ pack.xsd(10,46)-(10,53) default",
                "Info XMLESS9200: The default value '12:00:00' of 'Clock' is not applied to the generated member. @ pack.xsd(11,48)-(11,55) default",
                "Info XMLESS9200: The default value 'PT1H' of 'Span' is not applied to the generated member. @ pack.xsd(12,51)-(12,58) default",
                "Info XMLESS9200: The default value '00000000-0000-0000-0000-000000000001' of 'Id' is not applied to the generated member. @ pack.xsd(13,45)-(13,52) default",
                "Info XMLESS9200: The default value 'http://example.com/' of 'Link' is not applied to the generated member. @ pack.xsd(14,49)-(14,56) default",
                "Info XMLESS9200: The default value 'AA==' of 'Blob' is not applied to the generated member. @ pack.xsd(15,55)-(15,62) default",
                "Info XMLESS9200: The default value 'medium' of 'Level' is not applied to the generated member. @ pack.xsd(16,46)-(16,53) default");
        }

        [TestMethod]
        public void BuiltInSchemaTypesWithNoClrCounterpart_AreText()
        {
            // XML Schema Part 2, 3 and 4: the built-in types the mapper has no CLR type for are read and written as
            // their lexical form.
            string[] types =
            [
                "string", "normalizedString", "token", "language", "Name", "NCName", "ID", "IDREF", "IDREFS", "ENTITY",
                "ENTITIES", "NMTOKEN", "NMTOKENS", "NOTATION", "QName", "hexBinary", "gYear", "gMonth", "gDay",
                "gYearMonth", "gMonthDay", "nonNegativeInteger", "positiveInteger", "negativeInteger",
                "nonPositiveInteger", "anySimpleType", "dateTimeStamp", "yearMonthDuration", "dayTimeDuration",
            ];
            var schema = "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"><xs:element name=\"Row\"><xs:complexType><xs:sequence>"
                + string.Concat(types.Select(type => "<xs:element name=\"" + type + "\" type=\"xs:" + type + "\"/>"))
                + "</xs:sequence></xs:complexType></xs:element></xs:schema>";
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");
            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                new[] { "class XmlEssentials.Generated.Row [" + S + ".XmlRootAttribute(\"Row\")]" }
                    .Concat(types.Select(type => "  required string " + type + " [" + S + ".XmlElementAttribute(\"" + type + "\", IsNullable = false)]"))
                    .Concat(
                    [
                        "class XmlEssentials.Generated.RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Row>]",
                        "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Row> Row",
                    ]));
        }

        [TestMethod]
        public void FloatDefaultBeyondTheRangeOfFloat_IsNotApplied_AndIsReported()
        {
            // 1E39 is a double, and no float: the member would otherwise start as an expression that does not compile.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Rough" type="xs:float" default="1E39"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pack.xsd");
            diagnostics.Should().Equal("Info XMLESS9200: The default value '1E39' of 'Rough' is not applied to the generated member. @ pack.xsd(4,49)-(4,56) default");
            declared.Should().Equal(
                "class XmlEssentials.Generated.Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required float Rough",
                "class XmlEssentials.Generated.PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Pack>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Pack> Pack");
        }

        [TestMethod]
        public void SimpleContent_IsAValueWithTheAttributesOfTheExtension()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Price">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension base="xs:decimal">
                          <xs:attribute name="currency" type="xs:string" use="required"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "price.xsd");
            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class XmlEssentials.Generated.Price [" + S + ".XmlRootAttribute(\"Price\")]",
                "  required string currency [" + S + ".XmlAttributeAttribute(\"currency\")]",
                "  decimal Value [" + S + ".XmlTextAttribute]",
                "class XmlEssentials.Generated.PriceXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Price>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Price> Price");
            XmlSerializerXsdMappingTests.Execute(schema, "price.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Price currency=\"EUR\">9.50</Price>";
                        var context = new PriceXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Price)!;
                        return read.currency + "," + read.Value + "," + (XmlSerializer.Serialize(read, context.Price) == document);
                    }
                }
                """).Should().Be("EUR,9.50,True");
        }

        [TestMethod]
        public void NamesThatAreCSharpKeywords_AreMembersAndEnumerationValues()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Access">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="public"/>
                      <xs:enumeration value="private"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Field">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="default" type="xs:string"/>
                        <xs:element name="access" type="Access" default="private"/>
                      </xs:sequence>
                      <xs:attribute name="class" type="xs:string"/>
                      <xs:attribute name="fixed" type="xs:boolean"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            XmlSerializerXsdMappingTests.Execute(schema, "field.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Field class=\"wide\" fixed=\"true\"><default>x</default><access>public</access></Field>";
                        var context = new FieldXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Field)!;
                        var written = XmlSerializer.Serialize(read, context.Field);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true });
                        return string.Join("|", read.@class, read.@fixed, read.@default, read.access, written == document, written == reflected);
                    }
                }
                """).Should().Be("wide|True|x|public|True|True");
        }

        [TestMethod]
        public void EnumerationValuesThatStartWithADigit_AreMembersThatStartWithAnUnderscore()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Grade">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="1"/>
                      <xs:enumeration value="2a"/>
                    </xs:restriction>
                  </xs:simpleType>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "grade.xsd");
            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "enum XmlEssentials.Generated.Grade",
                "  _1 [" + S + ".XmlPropertyNameAttribute(\"1\")]",
                "  _2a [" + S + ".XmlPropertyNameAttribute(\"2a\")]",
                "class XmlEssentials.Generated.GradeXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Grade>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Grade> Grade");
        }

        [TestMethod]
        public void ConstructsInAPlaceNoSchemaMayHaveThem_AreIgnored_AndAreReported()
        {
            // An identity constraint belongs to an element declaration and xs:appinfo to an annotation (XML Schema
            // Part 1, 3.11.2 and 3.13.2). A schema that is being edited may have them elsewhere for a while.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:unique name="u">
                    <xs:selector xpath="."/>
                    <xs:field xpath="Id"/>
                  </xs:unique>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                        <xs:appinfo/>
                      </xs:sequence>
                      <xs:key name="k">
                        <xs:selector xpath="."/>
                        <xs:field xpath="Id"/>
                      </xs:key>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pack.xsd");
            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:unique in 'pack.xsd' is outside an element declaration. Move it into the xs:element it constrains. @ pack.xsd(1,3)-(1,12) xs:unique",
                "Warning XMLESS8101: The xs:appinfo in 'Pack' is outside an xs:annotation. Move it into one. @ pack.xsd(9,9)-(9,19) xs:appinfo",
                "Warning XMLESS8101: The xs:key in 'Pack' is outside an element declaration. Move it into the xs:element it constrains. @ pack.xsd(11,7)-(11,13) xs:key");
            declared.Should().Equal(
                "class XmlEssentials.Generated.Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class XmlEssentials.Generated.PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Pack>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Pack> Pack");
        }

        [TestMethod]
        public void SimpleTypesWhoseClassNamesMeet_AreReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="A-B">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="x"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:simpleType name="A_B">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="y"/>
                    </xs:restriction>
                  </xs:simpleType>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "ab.xsd");
            diagnostics.Should().Equal("Error XMLESS9000: The generated C# name 'A_B' is used more than once. Rename one of the schema components that produce it. @ ab.xsd(6,17)-(6,21) name");
            declared.Should().Equal(
                "enum XmlEssentials.Generated.A_B",
                "  x",
                "class XmlEssentials.Generated.AbXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.A_B>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.A_B> A_B");
        }

        [TestMethod]
        public void GroupReferenceThatRepeats_IsMappedAsMembersThatEachRepeat_AndIsReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:group name="Names">
                    <xs:sequence>
                      <xs:element name="Title" type="xs:string"/>
                      <xs:any namespace="##other"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:attributeGroup name="Audit">
                    <xs:attribute name="by" type="xs:string"/>
                    <xs:anyAttribute/>
                  </xs:attributeGroup>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:group ref="Names" maxOccurs="unbounded"/>
                      </xs:sequence>
                      <xs:attributeGroup ref="Audit"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pack.xsd");
            diagnostics.Should().Equal("Warning XMLESS9100: The repeating xs:group in 'Pack' is generated as one list per element, so their order is not kept. @ pack.xsd(14,30)-(14,39) maxOccurs");
            declared.Should().Equal(
                "class XmlEssentials.Generated.Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  string? by [" + S + ".XmlAttributeAttribute(\"by\")]",
                "  required System.Collections.Generic.List<string> Title",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class XmlEssentials.Generated.PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Pack>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Pack> Pack");
        }

        [TestMethod]
        public void AdditionalFileThatCannotBeRead_IsReported_AndNothingIsGenerated()
        {
            // Roslyn gives no text for an AdditionalFile it could not read.
            AdditionalText[] files = [new TestAdditionalText("root.xsd", null)];
            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            // With no text there is no place in it, and the start of the file is the place.
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8000: Schema 'root.xsd' could not be read. Check its path in AdditionalFiles. @ root.xsd(0,0)-(0,0) ");
            generated.Should().BeEmpty();
        }

        [TestMethod]
        public void RootNamespace_IsUsedWhenFileMetadataIsAbsent()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            var options = new TestAnalyzerConfigOptionsProvider(
                new TestAnalyzerConfigOptions(new Dictionary<string, string> { ["build_property.RootNamespace"] = "App" }),
                []);
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("root.xsd", schema)],
                options);
            diagnostics.Where(d => d.Id.StartsWith("XMLESS", System.StringComparison.Ordinal)).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class App.Generated.Root [" + S + ".XmlRootAttribute(\"Root\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class App.Generated.RootXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<App.Generated.Root>]",
                "  " + S + ".XmlTypeInfo<App.Generated.Root> Root");
        }

        [TestMethod]
        public void Redefine_ReportsXMLESS9100()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:redefine schemaLocation="other.xsd"/>
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Warning XMLESS9100: The xs:redefine in 'root.xsd' is not read, so the components it redefines are not generated. @ root.xsd(1,3)-(1,14) xs:redefine");
        }

        [TestMethod]
        public void IdentityConstraintsAndNotation_AreIgnored()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:notation name="jpeg" public="image/jpeg"/>
                  <xs:element name="Root">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                    <xs:key name="k">
                      <xs:selector xpath="."/>
                      <xs:field xpath="Id"/>
                    </xs:key>
                    <xs:unique name="u">
                      <xs:selector xpath="."/>
                      <xs:field xpath="Id"/>
                    </xs:unique>
                    <xs:keyref name="kr" refer="k">
                      <xs:selector xpath="."/>
                      <xs:field xpath="Id"/>
                    </xs:keyref>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Info XMLESS9200: The xs:notation in 'root.xsd' is not acted on. @ root.xsd(1,3)-(1,14) xs:notation");
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class XmlEssentials.Generated.Root [" + S + ".XmlRootAttribute(\"Root\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class XmlEssentials.Generated.RootXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Root>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Root> Root");
        }

        [TestMethod]
        public void NameCollision_ReportsXMLESS9000()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="A-B">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="A_B">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS9000: The generated C# name 'A_B' is used more than once. Rename one of the schema components that produce it. @ root.xsd(8,14)-(8,18) name");
        }

        [TestMethod]
        public void InvalidElementName_ReportsXMLESS8100()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="1bad">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            AdditionalText[] files = [new TestAdditionalText("root.xsd", schema)];
            var (_, diagnostics, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS8100: The schema name '1bad' is not a valid XML name. Rename it. @ root.xsd(1,14)-(1,18) name");
        }

        [TestMethod]
        public void ClassNames_AreSharedOnlyWithinOneNamespace()
        {
            const string first = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:first" elementFormDefault="qualified">
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            const string second = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:second" elementFormDefault="qualified">
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Total" type="xs:int"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            // Two schema files that generate into different namespaces may each have a class called Order.
            var options = new TestAnalyzerConfigOptionsProvider(
                TestAnalyzerConfigOptions.Empty,
                new Dictionary<string, AnalyzerConfigOptions>
                {
                    ["first.xsd"] = new TestAnalyzerConfigOptions(new Dictionary<string, string> { ["build_metadata.AdditionalFiles.XmlEssentialsNamespace"] = "App.First" }),
                    ["second.xsd"] = new TestAnalyzerConfigOptions(new Dictionary<string, string> { ["build_metadata.AdditionalFiles.XmlEssentialsNamespace"] = "App.Second" }),
                });
            AdditionalText[] files = [new TestAdditionalText("first.xsd", first), new TestAdditionalText("second.xsd", second)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, options);
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Should().Equal(
                "class App.First.Order [" + S + ".XmlRootAttribute(\"Order\", Namespace = \"urn:first\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class App.Second.Order [" + S + ".XmlRootAttribute(\"Order\", Namespace = \"urn:second\")]",
                "  required int Total",
                "class App.First.FirstXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<App.First.Order>]",
                "  " + S + ".XmlTypeInfo<App.First.Order> Order",
                "class App.Second.SecondXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<App.Second.Order>]",
                "  " + S + ".XmlTypeInfo<App.Second.Order> Order");
            compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();

            // In one namespace the second class cannot be generated, and that is reported.
            var (_, sameNamespace, _) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            GeneratorTestHost.DescribeSchemaDiagnostics(sameNamespace, files).Should().Equal(
                "Error XMLESS9000: The generated C# name 'Order' is used more than once. Rename one of the schema components that produce it. @ second.xsd(1,14)-(1,18) name");
        }

        [TestMethod]
        public void OrderSchema_KeepsItsTargetNamespace_WhenTheCallerSuppliesOptions()
        {
            const string source = """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        var context = new OrderXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var order = new Order { currency = "USD", Id = "A-1", Status = Status.Open, Qty = null, Line = [new Order_Line { Sku = "sku", Qty = 1 }] };
                        var xml = XmlSerializer.Serialize(order, context.Order);
                        var read = XmlSerializer.Deserialize(xml, context.Order)!;
                        var reflected = XmlSerializer.Serialize(order, new XmlSerializerOptions { OmitXmlDeclaration = true });
                        string wrong;
                        try
                        {
                            wrong = XmlSerializer.Deserialize("<Order><Id>A-1</Id></Order>", context.Order)!.Id!;
                        }
                        catch (XmlException ex)
                        {
                            wrong = ex.Message;
                        }

                        return xml + "\n" + (xml == reflected ? "same" : "reflection: " + reflected) + "\n" + read.Id + ":" + read.Line![0].Sku + "\n" + wrong;
                    }
                }
                """;
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(
                source,
                [new TestAdditionalText("order.xsd", OrderSchema)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            using var stream = new System.IO.MemoryStream();
            var emit = compilation.Emit(stream);
            emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics.Select(d => d.ToString())));
            stream.Position = 0;
            var loadContext = new System.Runtime.Loader.AssemblyLoadContext("XsdOrderOptions", isCollectible: true);
            var assembly = loadContext.LoadFromStream(stream);
            var result = (string)assembly.GetType("Use")!.GetMethod("Run")!.Invoke(null, null)!;
            loadContext.Unload();
            result.Should().Be(
                "<Order xmlns=\"urn:order\" currency=\"USD\"><Id>A-1</Id><Status>Open</Status><Qty xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Line><Sku>sku</Sku><Qty>1</Qty></Line></Order>\n" +
                "same\nA-1:sku\nThe root element is not in namespace 'urn:order'. Path: /Order | LineNumber: 1 | BytePositionInLine: 8.");
        }

        [TestMethod]
        public void MetadataOverridesNamespaceAndContextName()
        {
            var options = new TestAnalyzerConfigOptionsProvider(
                TestAnalyzerConfigOptions.Empty,
                new Dictionary<string, AnalyzerConfigOptions>
                {
                    ["order.xsd"] = new TestAnalyzerConfigOptions(new Dictionary<string, string>
                    {
                        ["build_metadata.AdditionalFiles.XmlEssentialsNamespace"] = "MyApp.Xml.Order",
                        ["build_metadata.AdditionalFiles.XmlEssentialsContext"] = "OrderXmlContext",
                    }),
                });
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("order.xsd", OrderSchema)],
                options);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Where(line => !line.StartsWith(' ')).Select(line => line.Split(' ')[0] + " " + line.Split(' ')[1]).Should().Equal(
                "enum MyApp.Xml.Order.Status",
                "class MyApp.Xml.Order.Order_Line",
                "class MyApp.Xml.Order.Order",
                "class MyApp.Xml.Order.OrderXmlContext");
        }

        [TestMethod]
        [DataRow("order.xsd", DisplayName = "a file named in lowercase")]
        [DataRow("Order.xsd", DisplayName = "a file named with a capital")]
        public void ContextName_IsTheFileNameWithACapital_AndXmlContext(string fileName)
        {
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText(fileName, OrderSchema)],
                null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Where(line => !line.StartsWith(' ')).Select(line => line.Split(' ')[0] + " " + line.Split(' ')[1]).Should().Equal(
                "enum XmlEssentials.Generated.Status",
                "class XmlEssentials.Generated.Order_Line",
                "class XmlEssentials.Generated.Order",
                "class XmlEssentials.Generated.OrderXmlContext");
        }

        [TestMethod]
        public void RootNamespace_SeedsGeneratedNamespace()
        {
            var options = new TestAnalyzerConfigOptionsProvider(
                new TestAnalyzerConfigOptions(new Dictionary<string, string>
                {
                    ["build_property.RootNamespace"] = "Contoso",
                }),
                new Dictionary<string, AnalyzerConfigOptions>());
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("order.xsd", OrderSchema)],
                options);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            XmlSerializerGeneratorTests.Declared(compilation, generated).Where(line => !line.StartsWith(' ')).Select(line => line.Split(' ')[0] + " " + line.Split(' ')[1]).Should().Equal(
                "enum Contoso.Generated.Status",
                "class Contoso.Generated.Order_Line",
                "class Contoso.Generated.Order",
                "class Contoso.Generated.OrderXmlContext");
        }

        [TestMethod]
        public void WsdlAdditionalFile_IsIgnored()
        {
            const string wsdl = """
                <definitions xmlns="http://schemas.xmlsoap.org/wsdl/">
                  <message name="Hello"/>
                </definitions>
                """;
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run(
                "public static class Marker { }",
                [new TestAdditionalText("service.wsdl", wsdl)],
                null);
            diagnostics.Where(d => d.Id.StartsWith("XMLESS")).Should().BeEmpty();
            generated.Should().BeEmpty();
        }

        #endregion

    }

}
