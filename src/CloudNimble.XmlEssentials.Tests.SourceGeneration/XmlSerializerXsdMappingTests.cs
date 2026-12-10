using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// What the XSD generator makes of each schema construct: the classes it declares, the documents those classes
    /// read and write, and what it reports about the constructs it does not map.
    /// </summary>
    [TestClass]
    public class XmlSerializerXsdMappingTests
    {

        #region Fields

        private const string S = XmlSerializerXsdGeneratorTests.S;

        /// <summary>
        /// The namespace of the generated types, as symbols print it.
        /// </summary>
        private const string G = "XmlEssentials.Generated.";

        private const string Xsi = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";

        private const string XsiType = S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType)";

        /// <summary>
        /// A schema with a base type that is abstract, two levels of extension, a named group, an attribute group,
        /// a global attribute, a named simple type that is not an enumeration, an enumeration whose value is not a
        /// C# identifier, a wrapper element, and members that are optional, nillable, or both.
        /// </summary>
        private const string ShapesSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:s="urn:shapes" targetNamespace="urn:shapes" elementFormDefault="qualified">
              <xs:simpleType name="Mode">
                <xs:restriction base="xs:string">
                  <xs:enumeration value="next-day"/>
                  <xs:enumeration value="Plain"/>
                </xs:restriction>
              </xs:simpleType>
              <xs:simpleType name="Percent">
                <xs:restriction base="xs:int">
                  <xs:minInclusive value="0"/>
                </xs:restriction>
              </xs:simpleType>
              <xs:attribute name="unit" type="xs:string"/>
              <xs:attributeGroup name="Audit">
                <xs:attribute name="by" type="xs:string"/>
                <xs:attribute name="rev" type="xs:int"/>
              </xs:attributeGroup>
              <xs:group name="Names">
                <xs:sequence>
                  <xs:element name="Title" type="xs:string"/>
                  <xs:element name="Alias" type="xs:string" minOccurs="0"/>
                </xs:sequence>
              </xs:group>
              <xs:complexType name="Shape" abstract="true">
                <xs:annotation>
                  <xs:documentation>Something that is drawn.</xs:documentation>
                </xs:annotation>
                <xs:sequence>
                  <xs:element name="Name" type="xs:string"/>
                </xs:sequence>
                <xs:attribute name="id" type="xs:int" use="required"/>
              </xs:complexType>
              <xs:complexType name="Circle">
                <xs:complexContent>
                  <xs:extension base="s:Shape">
                    <xs:sequence>
                      <xs:element name="Radius" type="xs:int"/>
                    </xs:sequence>
                    <xs:attribute name="fill" type="xs:string"/>
                  </xs:extension>
                </xs:complexContent>
              </xs:complexType>
              <xs:complexType name="Ring">
                <xs:complexContent>
                  <xs:extension base="s:Circle">
                    <xs:sequence>
                      <xs:element name="Inner" type="xs:int" minOccurs="0"/>
                    </xs:sequence>
                  </xs:extension>
                </xs:complexContent>
              </xs:complexType>
              <xs:element name="drawing" type="s:Drawing"/>
              <xs:complexType name="Drawing">
                <xs:sequence>
                  <xs:group ref="s:Names"/>
                  <xs:element name="Main" type="s:Shape"/>
                  <xs:element name="Extra" type="s:Circle" minOccurs="0" maxOccurs="unbounded"/>
                  <xs:element name="Opacity" type="s:Percent" minOccurs="0"/>
                  <xs:element name="Mode" type="s:Mode" minOccurs="0"/>
                  <xs:element name="Tags">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Tag" type="xs:string" minOccurs="0" maxOccurs="unbounded"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Note" type="xs:string" nillable="true"/>
                  <xs:element name="Count" type="xs:int" nillable="true" minOccurs="0"/>
                  <xs:element name="Size">
                    <xs:simpleType>
                      <xs:restriction base="xs:decimal"/>
                    </xs:simpleType>
                  </xs:element>
                </xs:sequence>
                <xs:attribute ref="s:unit"/>
                <xs:attribute name="scale" type="xs:double"/>
                <xs:attributeGroup ref="s:Audit"/>
              </xs:complexType>
            </xs:schema>
            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void ShapesSchema_DeclaresClassesForTypes_WithInheritanceAndOptionalMembers()
        {
            var (declared, diagnostics) = Generate(ShapesSchema, "shapes.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "enum " + G + "Mode",
                "  next_day [" + S + ".XmlPropertyNameAttribute(\"next-day\")]",
                "  Plain",
                "class " + G + "Drawing [" + S + ".XmlRootAttribute(\"drawing\", Namespace = \"urn:shapes\")]",
                "  string? unit [" + S + ".XmlAttributeAttribute(\"unit\", Namespace = \"urn:shapes\")]",
                "  double? scale [" + S + ".XmlAttributeAttribute(\"scale\")]",
                "  string? by [" + S + ".XmlAttributeAttribute(\"by\")]",
                "  int? rev [" + S + ".XmlAttributeAttribute(\"rev\")]",
                "  required string Title [" + S + ".XmlElementAttribute(\"Title\", IsNullable = false)]",
                "  string? Alias [" + S + ".XmlElementAttribute(\"Alias\", IsNullable = false)]",
                "  required " + G + "Shape Main [" + S + ".XmlElementAttribute(\"Main\", IsNullable = false)]",
                "  System.Collections.Generic.List<" + G + "Circle> Extra",
                "  int? Opacity [" + S + ".XmlElementAttribute(\"Opacity\", IsNullable = false)]",
                "  " + G + "Mode? Mode [" + S + ".XmlElementAttribute(\"Mode\", IsNullable = false)]",
                "  required System.Collections.Generic.List<string> Tags [" + S + ".XmlArrayAttribute(\"Tags\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Tag\")]",
                "  required string? Note",
                "  int? Count",
                "  required decimal Size",
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"Shape\", Namespace = \"urn:shapes\"), " + XsiType + ", " + S + ".XmlDerivedTypeAttribute<" + G + "Circle>(\"Circle\"), " + S + ".XmlDerivedTypeAttribute<" + G + "Ring>(\"Ring\")]",
                "  required int id [" + S + ".XmlAttributeAttribute(\"id\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Circle : Shape [" + S + ".XmlRootAttribute(\"Circle\", Namespace = \"urn:shapes\"), " + XsiType + ", " + S + ".XmlDerivedTypeAttribute<" + G + "Ring>(\"Ring\")]",
                "  string? fill [" + S + ".XmlAttributeAttribute(\"fill\")]",
                "  required int Radius",
                "class " + G + "Ring : Circle [" + S + ".XmlRootAttribute(\"Ring\", Namespace = \"urn:shapes\")]",
                "  int? Inner [" + S + ".XmlElementAttribute(\"Inner\", IsNullable = false)]",
                "class " + G + "ShapesXmlContext : XmlSerializerContext [" + string.Join(", ", new[] { "Mode", "Drawing", "Shape", "Circle", "Ring" }.Select(name => S + ".XmlSerializableAttribute<" + G + name + ">")) + "]",
                "  " + S + ".XmlTypeInfo<" + G + "Mode> Mode",
                "  " + S + ".XmlTypeInfo<" + G + "Drawing> Drawing",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Circle> Circle",
                "  " + S + ".XmlTypeInfo<" + G + "Ring> Ring");
        }

        [TestMethod]
        public void ShapesSchema_ReadsASchemaValidDocument_AndWritesItBack_AsReflectionDoes()
        {
            Execute(ShapesSchema, "shapes.xsd", """
                using System;
                using System.Linq;
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        // A document as another producer writes it: a prefix for the namespace, and the same prefix
                        // in the value of xsi:type.
                        const string document =
                            "<d:drawing xmlns:d=\"urn:shapes\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" d:unit=\"mm\" scale=\"1.5\" rev=\"2\">" +
                            "<d:Title>t</d:Title>" +
                            "<d:Main xsi:type=\"d:Ring\" id=\"1\"><d:Name>m</d:Name><d:Radius>3</d:Radius><d:Inner>1</d:Inner></d:Main>" +
                            "<d:Extra id=\"2\" fill=\"red\"><d:Name>c</d:Name><d:Radius>4</d:Radius></d:Extra>" +
                            "<d:Extra xsi:type=\"d:Ring\" id=\"3\"><d:Name>r</d:Name><d:Radius>5</d:Radius></d:Extra>" +
                            "<d:Mode>next-day</d:Mode>" +
                            "<d:Tags><d:Tag>a</d:Tag><d:Tag>b</d:Tag></d:Tags>" +
                            "<d:Note xsi:nil=\"true\"/>" +
                            "<d:Size>2.50</d:Size>" +
                            "</d:drawing>";
                        var options = new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:shapes" };
                        var context = new ShapesXmlContext(options);
                        var read = XmlSerializer.Deserialize(document, context.Drawing)!;
                        var main = (Ring)read.Main!;
                        var shown = string.Join("|",
                            read.unit, read.scale, read.by ?? "null", read.rev, read.Title, read.Alias ?? "null",
                            main.id + ":" + main.Name + ":" + main.Radius + ":" + main.Inner,
                            string.Join(",", read.Extra!.Select(e => e.GetType().Name + ":" + e.id + ":" + (e.fill ?? "null") + ":" + e.Radius + ":" + ((e as Ring)?.Inner.ToString() ?? "-"))),
                            read.Opacity?.ToString() ?? "null", read.Mode, string.Join(",", read.Tags!), read.Note ?? "null", read.Count?.ToString() ?? "null", read.Size);
                        var written = XmlSerializer.Serialize(read, context.Drawing);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:shapes" });
                        var again = XmlSerializer.Serialize(XmlSerializer.Deserialize(written, context.Drawing)!, context.Drawing);
                        return shown + "\n" + written + "\n" + (written == reflected ? "same" : "reflection: " + reflected) + "\n" + (written == again ? "stable" : "again: " + again);
                    }
                }
                """).Should().Be(
                    "mm|1.5|null|2|t|null|1:m:3:1|Circle:2:red:4:-,Ring:3:null:5:|null|next_day|a,b|null|null|2.50\n" +
                    "<drawing xmlns=\"urn:shapes\" xmlns:ns1=\"urn:shapes\" ns1:unit=\"mm\" scale=\"1.5\" rev=\"2\"><Title>t</Title>" +
                    "<Main" + Xsi + " xsi:type=\"Ring\" id=\"1\"><Name>m</Name><Radius>3</Radius><Inner>1</Inner></Main>" +
                    "<Extra id=\"2\" fill=\"red\"><Name>c</Name><Radius>4</Radius></Extra>" +
                    "<Extra" + Xsi + " xsi:type=\"Ring\" id=\"3\"><Name>r</Name><Radius>5</Radius></Extra>" +
                    "<Mode>next-day</Mode><Tags><Tag>a</Tag><Tag>b</Tag></Tags>" +
                    "<Note" + Xsi + " xsi:nil=\"true\"/><Count" + Xsi + " xsi:nil=\"true\"/><Size>2.50</Size></drawing>\n" +
                    "same\n" +
                    "stable");
        }

        [TestMethod]
        public void LongSequence_KeepsTheOrderOfTheSchema()
        {
            var elements = string.Join("", Enumerable.Range(1, 24).Select(i => "<xs:element name=\"E" + i + "\" type=\"xs:int\"/>"));
            var (declared, diagnostics) = Generate(
                "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\"><xs:element name=\"Row\"><xs:complexType><xs:sequence>" + elements
                + "</xs:sequence><xs:attribute name=\"a\" type=\"xs:string\"/></xs:complexType></xs:element></xs:schema>",
                "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Take(26).Should().Equal(
                new[] { "class XmlEssentials.Generated.Row [" + S + ".XmlRootAttribute(\"Row\")]", "  string? a [" + S + ".XmlAttributeAttribute(\"a\")]" }
                    .Concat(Enumerable.Range(1, 24).Select(i => "  required int E" + i)));
        }

        [TestMethod]
        public void WhatIsNotInTheSchemaOrIsNotEnforced_IsReported_AndTheRestIsGenerated()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:t="urn:t" targetNamespace="urn:t">
                  <xs:element name="shape" type="t:Shape"/>
                  <xs:element name="figure" type="t:Shape"/>
                  <xs:element name="circle" type="t:Circle" substitutionGroup="t:shape"/>
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string" default="none"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Circle">
                    <xs:complexContent>
                      <xs:restriction base="t:Shape">
                        <xs:sequence>
                          <xs:element name="Name" type="xs:string"/>
                        </xs:sequence>
                      </xs:restriction>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="Page">
                    <xs:sequence>
                      <xs:element ref="t:shape"/>
                      <xs:element ref="t:missing"/>
                      <xs:choice>
                        <xs:element name="Card" type="xs:string"/>
                        <xs:element name="Cash" type="xs:int"/>
                      </xs:choice>
                      <xs:sequence maxOccurs="unbounded">
                        <xs:element name="Key" type="xs:string"/>
                        <xs:element name="Value" type="xs:int"/>
                      </xs:sequence>
                      <xs:group ref="t:Gone"/>
                    </xs:sequence>
                    <xs:attribute name="version" type="xs:int" fixed="2"/>
                    <xs:attribute name="skip" type="xs:int" use="prohibited"/>
                    <xs:attribute ref="t:absent"/>
                    <xs:attribute ref="xml:lang"/>
                    <xs:attributeGroup ref="t:Lost"/>
                  </xs:complexType>
                  <xs:complexType name="Foreign">
                    <xs:complexContent>
                      <xs:extension base="t:Elsewhere">
                        <xs:sequence>
                          <xs:element name="Own" type="xs:string"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "t.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS9100: The elements 'shape', 'figure' share the type 'Shape', and its class has one root name, 'shape'. @ t.xsd(4,3)-(4,17) xs:complexType",
                "Info XMLESS9200: 'Circle' is generated as a class derived from 'Shape', and what it restricts is not enforced. @ t.xsd(11,7)-(11,21) xs:restriction",
                "Warning XMLESS8101: The element 'missing' that 'Page' refers to is not in the schema. Declare a global element named 'missing'. @ t.xsd(21,18)-(21,21) ref",
                "Warning XMLESS8101: The group 'Gone' that 'Page' refers to is not in the schema. Define a group named 'Gone'. @ t.xsd(30,16)-(30,19) ref",
                "Warning XMLESS8101: The attribute 'absent' that a ref names is not in the schema. Declare a global attribute named 'absent'. @ t.xsd(34,18)-(34,21) ref",
                "Warning XMLESS8101: The attribute group 'Lost' that 'Page' refers to is not in the schema. Define an attribute group named 'Lost'. @ t.xsd(36,23)-(36,26) ref",
                "Warning XMLESS8101: The base type 'Elsewhere' of 'Foreign' is not a complex type of the schema. Name a complex type in base. @ t.xsd(40,20)-(40,24) base");
            declared.Should().Equal(
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"shape\", Namespace = \"urn:t\"), " + S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType), " + S + ".XmlDerivedTypeAttribute<" + G + "Circle>(\"Circle\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", Namespace = \"\", IsNullable = false)]",
                "class " + G + "Circle : Shape [" + S + ".XmlRootAttribute(\"circle\", Namespace = \"urn:t\")]",
                "class " + G + "Page [" + S + ".XmlRootAttribute(\"Page\", Namespace = \"urn:t\")]",
                "  int version [" + S + ".XmlAttributeAttribute(\"version\")]",
                "  string? absent [" + S + ".XmlAttributeAttribute(\"absent\", Namespace = \"urn:t\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\", Namespace = \"http://www.w3.org/XML/1998/namespace\")]",
                "  required " + G + "Shape shape [" + S + ".XmlElementAttribute<" + G + "Shape>(\"shape\", Namespace = \"urn:t\"), " + S + ".XmlElementAttribute<" + G + "Circle>(\"circle\", Namespace = \"urn:t\")]",
                "  required string missing [" + S + ".XmlElementAttribute(\"missing\", Namespace = \"urn:t\", IsNullable = false)]",
                "  required object Item [" + S + ".XmlElementAttribute<System.String>(\"Card\", Namespace = \"\"), " + S + ".XmlElementAttribute<System.Int32>(\"Cash\", Namespace = \"\")]",
                "  required System.Collections.Generic.List<object> Items [" + S + ".XmlElementAttribute<System.String>(\"Key\", Namespace = \"\"), " + S + ".XmlElementAttribute<System.Int32>(\"Value\", Namespace = \"\")]",
                "class " + G + "Foreign [" + S + ".XmlRootAttribute(\"Foreign\", Namespace = \"urn:t\")]",
                "  required string Own [" + S + ".XmlElementAttribute(\"Own\", Namespace = \"\", IsNullable = false)]",
                "class " + G + "TXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Shape>, " + S + ".XmlSerializableAttribute<" + G + "Circle>, " + S + ".XmlSerializableAttribute<" + G + "Page>, " + S + ".XmlSerializableAttribute<" + G + "Foreign>]",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Circle> Circle",
                "  " + S + ".XmlTypeInfo<" + G + "Page> Page",
                "  " + S + ".XmlTypeInfo<" + G + "Foreign> Foreign");
        }

        [TestMethod]
        public void NameCollisions_InsideAClassAndAnEnumeration_AreReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Kind">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="a-b"/>
                      <xs:enumeration value="a_b"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Item">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="id" type="xs:string"/>
                        <xs:element name="Item" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute name="id" type="xs:int"/>
                    </xs:complexType>
                  </xs:element>
                  <xs:complexType name="Item">
                    <xs:sequence>
                      <xs:element name="Other" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "c.xsd");

            diagnostics.Should().Equal(
                "Error XMLESS9000: The generated C# name 'Kind.a_b' is used more than once. Rename one of the schema components that produce it. @ c.xsd(1,3)-(1,16) xs:simpleType",
                "Error XMLESS9000: The generated C# name 'Item.Item' is used more than once. Rename one of the schema components that produce it. @ c.xsd(8,5)-(8,19) xs:complexType",
                "Error XMLESS9000: The generated C# name 'Item.id' is used more than once. Rename one of the schema components that produce it. @ c.xsd(8,5)-(8,19) xs:complexType",
                "Error XMLESS9000: The generated C# name 'Item' is used more than once. Rename one of the schema components that produce it. @ c.xsd(16,18)-(16,22) name");
            declared.Should().Equal(
                "enum " + G + "Kind",
                "  a_b [" + S + ".XmlPropertyNameAttribute(\"a-b\")]",
                "class " + G + "Item [" + S + ".XmlRootAttribute(\"Item\")]",
                "  required string id [" + S + ".XmlElementAttribute(\"id\", IsNullable = false)]",
                "class " + G + "CXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Kind>, " + S + ".XmlSerializableAttribute<" + G + "Item>]",
                "  " + S + ".XmlTypeInfo<" + G + "Kind> Kind",
                "  " + S + ".XmlTypeInfo<" + G + "Item> Item");
        }

        [TestMethod]
        public void TypesAndGroupsThatReferToThemselves_AreGeneratedWithoutFollowingTheCircle()
        {
            // No schema may say any of this, and a schema that is being edited may say it for a while. The build
            // must end, with classes that compile.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Loop">
                    <xs:restriction base="Loop"/>
                  </xs:simpleType>
                  <xs:group name="G">
                    <xs:sequence>
                      <xs:element name="InGroup" type="Loop"/>
                      <xs:group ref="G"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:attributeGroup name="AG">
                    <xs:attribute name="inGroup" type="xs:int"/>
                    <xs:attributeGroup ref="AG"/>
                  </xs:attributeGroup>
                  <xs:complexType name="A">
                    <xs:complexContent>
                      <xs:extension base="B">
                        <xs:sequence>
                          <xs:group ref="G"/>
                        </xs:sequence>
                        <xs:attributeGroup ref="AG"/>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="B">
                    <xs:complexContent>
                      <xs:extension base="A">
                        <xs:sequence>
                          <xs:element name="Own" type="A" minOccurs="0"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "loop.xsd");

            diagnostics.Should().BeEmpty();
            declared.Where(line => !line.StartsWith(' ')).Select(line => line.Split('[')[0].TrimEnd()).Should().Equal(
                "class " + G + "B",
                "class " + G + "A : B",
                "class " + G + "LoopXmlContext : XmlSerializerContext");
            declared.Where(line => line.StartsWith(' ') && !line.Contains("XmlTypeInfo")).Select(line => line.Split('[')[0].TrimEnd()).Should().Equal(
                "  " + G + "A? Own",
                "  int? inGroup",
                "  required string InGroup");
        }

        [TestMethod]
        public void ReferenceToAGlobalElement_UsesTheClassOfThatElement()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Line">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Sku" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="Line" maxOccurs="unbounded"/>
                        <xs:element name="Lines">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element ref="Line" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "r.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class XmlEssentials.Generated.Line [" + S + ".XmlRootAttribute(\"Line\")]",
                "  required string Sku [" + S + ".XmlElementAttribute(\"Sku\", IsNullable = false)]",
                "class XmlEssentials.Generated.Order [" + S + ".XmlRootAttribute(\"Order\")]",
                "  required System.Collections.Generic.List<XmlEssentials.Generated.Line> Line",
                "  required System.Collections.Generic.List<XmlEssentials.Generated.Line> Lines [" + S + ".XmlArrayAttribute(\"Lines\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Line\")]",
                "class XmlEssentials.Generated.RXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Line>, " + S + ".XmlSerializableAttribute<XmlEssentials.Generated.Order>]",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Line> Line",
                "  " + S + ".XmlTypeInfo<XmlEssentials.Generated.Order> Order");
            Execute(schema, "r.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Order><Line><Sku>a</Sku></Line><Line><Sku>b</Sku></Line><Lines><Line><Sku>c</Sku></Line></Lines></Order>";
                        var context = new RXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Order)!;
                        return read.Line!.Count + "," + read.Lines![0].Sku + "," + (XmlSerializer.Serialize(read, context.Order) == document);
                    }
                }
                """).Should().Be("2,c,True");
        }

        [TestMethod]
        public void SubstitutionGroupsAndDerivationsThatFormACircle_AreGeneratedWithoutFollowingIt()
        {
            // No schema may say this (XML Schema Part 1, 3.3.6 and 3.4.6), and one that is being edited may say it
            // for a while. x and y stand for each other, and A and B derive from each other, so A is no Shape.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="A">
                    <xs:complexContent>
                      <xs:extension base="B"/>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="B">
                    <xs:complexContent>
                      <xs:extension base="A"/>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:element name="x" type="xs:string" substitutionGroup="y"/>
                  <xs:element name="y" type="xs:string" substitutionGroup="x"/>
                  <xs:element name="h" type="Shape"/>
                  <xs:element name="s" type="A" substitutionGroup="h"/>
                  <xs:element name="Page">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="x"/>
                        <xs:element ref="h"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "loop.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The type of 's' does not derive from 'Shape', the type of its substitution group head 'h'. Derive it from 'Shape'. @ loop.xsd(19,3)-(19,13) xs:element");
            declared.SkipWhile(line => !line.StartsWith("class " + G + "Page ", System.StringComparison.Ordinal)).Take(3).Should().Equal(
                "class " + G + "Page [" + S + ".XmlRootAttribute(\"Page\")]",
                "  required " + S + ".XmlNamedValue x [" + S + ".XmlElementAttribute<System.String>(\"x\"), " + S + ".XmlElementAttribute<System.String>(\"y\")]",
                "  required object h [" + S + ".XmlElementAttribute<" + G + "Shape>(\"h\"), " + S + ".XmlElementAttribute<" + G + "A>(\"s\")]");
        }

        [TestMethod]
        public void SimpleContentOfAnEnumeration_IsAValueOfTheEnumeration()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Level">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="low"/>
                      <xs:enumeration value="high"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Reading">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension base="Level">
                          <xs:attribute name="unit" type="xs:string"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "reading.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "enum " + G + "Level",
                "  low",
                "  high",
                "class " + G + "Reading [" + S + ".XmlRootAttribute(\"Reading\")]",
                "  string? unit [" + S + ".XmlAttributeAttribute(\"unit\")]",
                "  " + G + "Level Value [" + S + ".XmlTextAttribute]",
                "class " + G + "ReadingXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Level>, " + S + ".XmlSerializableAttribute<" + G + "Reading>]",
                "  " + S + ".XmlTypeInfo<" + G + "Level> Level",
                "  " + S + ".XmlTypeInfo<" + G + "Reading> Reading");
            Execute(schema, "reading.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Reading unit=\"V\">high</Reading>";
                        var context = new ReadingXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Reading)!;
                        return read.unit + "," + read.Value + "," + (XmlSerializer.Serialize(read, context.Reading) == document);
                    }
                }
                """).Should().Be("V,high,True");
        }

        [TestMethod]
        public void ComplexContentThatExtendsAnyType_HasItsOwnMembers_AndIsNotReported()
        {
            // xs:anyType is the base of every complex type (XML Schema Part 1, 3.4.7), so the extension adds
            // members to nothing.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:complexType>
                      <xs:complexContent>
                        <xs:extension base="xs:anyType">
                          <xs:sequence>
                            <xs:element name="Text" type="xs:string"/>
                          </xs:sequence>
                        </xs:extension>
                      </xs:complexContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "note.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Note [" + S + ".XmlRootAttribute(\"Note\")]",
                "  required string Text [" + S + ".XmlElementAttribute(\"Text\", IsNullable = false)]",
                "class " + G + "NoteXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Note>]",
                "  " + S + ".XmlTypeInfo<" + G + "Note> Note");
        }

        [TestMethod]
        public void ElementThatMayOccurANumberOfTimes_IsAList_AndOneThatOccursOnce_IsNot()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Hand">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Card" type="xs:string" maxOccurs="5"/>
                        <xs:element name="Owner" type="xs:string" maxOccurs="1"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "hand.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Hand [" + S + ".XmlRootAttribute(\"Hand\")]",
                "  required System.Collections.Generic.List<string> Card",
                "  required string Owner [" + S + ".XmlElementAttribute(\"Owner\", IsNullable = false)]",
                "class " + G + "HandXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Hand>]",
                "  " + S + ".XmlTypeInfo<" + G + "Hand> Hand");
        }

        [TestMethod]
        public void ElementOfAnEmptyAnonymousType_IsAClassWithNoMembers()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Urgent">
                          <xs:complexType/>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "order.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Order_Urgent [" + S + ".XmlRootAttribute(\"Urgent\")]",
                "class " + G + "Order [" + S + ".XmlRootAttribute(\"Order\")]",
                "  required " + G + "Order_Urgent Urgent [" + S + ".XmlElementAttribute(\"Urgent\", IsNullable = false)]",
                "class " + G + "OrderXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Order_Urgent>, " + S + ".XmlSerializableAttribute<" + G + "Order>]",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Urgent> Order_Urgent",
                "  " + S + ".XmlTypeInfo<" + G + "Order> Order");
        }

        [TestMethod]
        public void ReferencesWithNoLocalName_AreReported()
        {
            // A ref is a QName (XML Schema Part 1, 3.3.2, 3.2.2, 3.7.2 and 3.6.2), so ":" and "p:" name nothing.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:p="urn:p">
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                        <xs:group ref=":"/>
                        <xs:element ref="p:"/>
                      </xs:sequence>
                      <xs:attributeGroup ref="p:"/>
                      <xs:attribute ref=":"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "pack.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:group in 'Pack' has ref ':', which has no local name. Add the local name after the prefix. @ pack.xsd(5,18)-(5,21) ref",
                "Warning XMLESS8101: The xs:element in 'Pack' has ref 'p:', which has no local name. Add the local name after the prefix. @ pack.xsd(6,20)-(6,23) ref",
                "Warning XMLESS8101: The xs:attributeGroup in 'Pack' has ref 'p:', which has no local name. Add the local name after the prefix. @ pack.xsd(8,25)-(8,28) ref",
                "Warning XMLESS8101: The xs:attribute in 'Pack' has ref ':', which has no local name. Add the local name after the prefix. @ pack.xsd(9,20)-(9,23) ref");
            declared.Should().Equal(
                "class " + G + "Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class " + G + "PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Pack>]",
                "  " + S + ".XmlTypeInfo<" + G + "Pack> Pack");
        }

        [TestMethod]
        public void GroupReferencesWithNoRef_AreReported()
        {
            // In a content model, xs:group and xs:attributeGroup must have ref (XML Schema Part 1, 3.7.2 and 3.6.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Id" type="xs:string"/>
                        <xs:group/>
                      </xs:sequence>
                      <xs:attributeGroup/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "pack.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:group in 'Pack' has no ref. Add a ref attribute. @ pack.xsd(5,9)-(5,17) xs:group",
                "Warning XMLESS8101: The xs:attributeGroup in 'Pack' has no ref. Add a ref attribute. @ pack.xsd(7,7)-(7,24) xs:attributeGroup");
            declared.Should().Equal(
                "class " + G + "Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required string Id [" + S + ".XmlElementAttribute(\"Id\", IsNullable = false)]",
                "class " + G + "PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Pack>]",
                "  " + S + ".XmlTypeInfo<" + G + "Pack> Pack");
        }

        [TestMethod]
        public void ComplexContentExtensionWithNoBase_IsReported()
        {
            // xs:extension must have base (XML Schema Part 1, 3.4.2). The generator cannot know what it extends.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:complexType>
                      <xs:complexContent>
                        <xs:extension>
                          <xs:sequence>
                            <xs:element name="Text" type="xs:string"/>
                          </xs:sequence>
                        </xs:extension>
                      </xs:complexContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics) = Generate(schema, "note.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The xs:extension in 'Note' has no base. Add a base attribute. @ note.xsd(4,9)-(4,21) xs:extension");
        }

        [TestMethod]
        public void SimpleContentExtensionWithNoBase_IsReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Price">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension>
                          <xs:attribute name="currency" type="xs:string"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics) = Generate(schema, "price.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The xs:extension in 'Price' has no base. Add a base attribute. @ price.xsd(4,9)-(4,21) xs:extension");
        }

        [TestMethod]
        public void SimpleTypeRestrictionWithNoBase_IsReported()
        {
            // xs:restriction of a simple type must have base or a simple type of its own (XML Schema Part 2, 4.1.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Code">
                    <xs:restriction>
                      <xs:maxLength value="4"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Code" type="Code"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics) = Generate(schema, "pack.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The restriction of the simple type 'Code' has no base. Add a base attribute. @ pack.xsd(2,5)-(2,19) xs:restriction");
        }

        [TestMethod]
        public void MaxOccursThatIsNotANumber_IsReported()
        {
            // maxOccurs is a nonNegativeInteger or 'unbounded' (XML Schema Part 1, 3.9.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Hand">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Card" type="xs:string" maxOccurs="many"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics) = Generate(schema, "hand.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The xs:element 'Card' in 'Hand' has maxOccurs 'many', which is neither a number nor 'unbounded'. Set maxOccurs to a non-negative integer. @ hand.xsd(4,49)-(4,58) maxOccurs");
        }

        [TestMethod]
        public void UnqualifiedFormInASchemaWithNoTargetNamespace_LeavesTheElementInNoNamespace()
        {
            // With no target namespace every element is in no namespace, so form has nothing to change
            // (XML Schema Part 1, 3.3.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Loose">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Inner" type="xs:string" form="unqualified"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "loose.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Loose [" + S + ".XmlRootAttribute(\"Loose\")]",
                "  required string Inner [" + S + ".XmlElementAttribute(\"Inner\", IsNullable = false)]",
                "class " + G + "LooseXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Loose>]",
                "  " + S + ".XmlTypeInfo<" + G + "Loose> Loose");
            Execute(schema, "loose.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Loose><Inner>x</Inner></Loose>";
                        var context = new LooseXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Loose)!;
                        return read.Inner + "," + (XmlSerializer.Serialize(read, context.Loose) == document);
                    }
                }
                """).Should().Be("x,True");
        }

        [TestMethod]
        public void AttributeDefaultsThatAreNotOfTheType_AreNotApplied_AndTheAttributesStayOptional()
        {
            // 999 is beyond xs:byte, and neither 'nope' nor 'maybe' is a lexical form of xs:decimal or xs:boolean.
            // With no default the attribute may be absent, so a value type becomes nullable.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Tiny">
                    <xs:complexType>
                      <xs:attribute name="n" type="xs:byte" default="999"/>
                      <xs:attribute name="m" type="xs:decimal" default="nope"/>
                      <xs:attribute name="f" type="xs:boolean" default="maybe"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "tiny.xsd");

            diagnostics.Should().Equal(
                "Info XMLESS9200: The default value '999' of 'n' is not applied to the generated member. @ tiny.xsd(3,44)-(3,51) default",
                "Info XMLESS9200: The default value 'nope' of 'm' is not applied to the generated member. @ tiny.xsd(4,47)-(4,54) default",
                "Info XMLESS9200: The default value 'maybe' of 'f' is not applied to the generated member. @ tiny.xsd(5,47)-(5,54) default");
            declared.Should().Equal(
                "class " + G + "Tiny [" + S + ".XmlRootAttribute(\"Tiny\")]",
                "  sbyte? n [" + S + ".XmlAttributeAttribute(\"n\")]",
                "  decimal? m [" + S + ".XmlAttributeAttribute(\"m\")]",
                "  bool? f [" + S + ".XmlAttributeAttribute(\"f\")]",
                "class " + G + "TinyXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Tiny>]",
                "  " + S + ".XmlTypeInfo<" + G + "Tiny> Tiny");
        }

        [TestMethod]
        public void GroupReferencedTwiceInOneSequence_IsReportedAsANameUsedTwice()
        {
            // The content model is valid (Title twice, of one type), and a class cannot have two members named Title.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:group name="Names">
                    <xs:sequence>
                      <xs:element name="Title" type="xs:string"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:element name="Pack">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:group ref="Names"/>
                        <xs:group ref="Names"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "pack.xsd");

            diagnostics.Should().Equal("Error XMLESS9000: The generated C# name 'Pack.Title' is used more than once. Rename one of the schema components that produce it. @ pack.xsd(7,5)-(7,19) xs:complexType");
            declared.Should().Equal(
                "class " + G + "Pack [" + S + ".XmlRootAttribute(\"Pack\")]",
                "  required string Title [" + S + ".XmlElementAttribute(\"Title\", IsNullable = false)]",
                "class " + G + "PackXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Pack>]",
                "  " + S + ".XmlTypeInfo<" + G + "Pack> Pack");
        }

        [TestMethod]
        public void ElementThatHoldsMoreThanOneRepeatingElement_IsAClass_AndNotAList()
        {
            // Only an element whose content is one repeating element, and nothing else, wraps a list.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Lines">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Line" type="xs:string" maxOccurs="unbounded"/>
                              <xs:element name="Total" type="xs:int"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                        <xs:element name="Notes">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Note" type="xs:string" maxOccurs="unbounded"/>
                            </xs:sequence>
                            <xs:attribute name="count" type="xs:int"/>
                          </xs:complexType>
                        </xs:element>
                        <xs:element name="Text">
                          <xs:complexType mixed="true">
                            <xs:sequence>
                              <xs:element name="b" type="xs:string" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                        <xs:element name="Tags">
                          <xs:complexType>
                            <xs:sequence maxOccurs="unbounded">
                              <xs:any namespace="##other" processContents="skip"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "order.xsd");

            diagnostics.Should().Equal("Warning XMLESS9100: The repeating xs:sequence in 'Order_Tags' is generated as one list per element, so their order is not kept. @ order.xsd(29,25)-(29,34) maxOccurs");
            declared.Should().Equal(
                "class " + G + "Order_Lines [" + S + ".XmlRootAttribute(\"Lines\")]",
                "  required System.Collections.Generic.List<string> Line",
                "  required int Total",
                "class " + G + "Order_Notes [" + S + ".XmlRootAttribute(\"Notes\")]",
                "  int? count [" + S + ".XmlAttributeAttribute(\"count\")]",
                "  required System.Collections.Generic.List<string> Note",
                "class " + G + "Order_Text [" + S + ".XmlRootAttribute(\"Text\")]",
                "  System.Collections.Generic.List<" + S + ".XmlMixedContentItem> Content [" + S + ".XmlMixedAttribute]",
                "class " + G + "Order_Tags [" + S + ".XmlRootAttribute(\"Tags\")]",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "Order [" + S + ".XmlRootAttribute(\"Order\")]",
                "  required " + G + "Order_Lines Lines [" + S + ".XmlElementAttribute(\"Lines\", IsNullable = false)]",
                "  required " + G + "Order_Notes Notes [" + S + ".XmlElementAttribute(\"Notes\", IsNullable = false)]",
                "  required " + G + "Order_Text Text [" + S + ".XmlElementAttribute(\"Text\", IsNullable = false)]",
                "  required " + G + "Order_Tags Tags [" + S + ".XmlElementAttribute(\"Tags\", IsNullable = false)]",
                "class " + G + "OrderXmlContext : XmlSerializerContext [" + string.Join(", ", new[] { G + "Order_Lines", G + "Order_Notes", G + "Order_Text", G + "Order_Tags", G + "Order", S + ".XmlMixedText" }.Select(name => S + ".XmlSerializableAttribute<" + name + ">")) + "]",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Lines> Order_Lines",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Notes> Order_Notes",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Text> Order_Text",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Tags> Order_Tags",
                "  " + S + ".XmlTypeInfo<" + G + "Order> Order",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlMixedText> XmlMixedText");
        }

        [TestMethod]
        public void AnonymousTypesWhoseClassNamesMeet_AreReported()
        {
            // The class of an anonymous type is named for the element and its owner, and two owners can make one name.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="A">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="B_C">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="One" type="xs:string"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="A_B">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="C">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Two" type="xs:string"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics) = Generate(schema, "names.xsd");

            diagnostics.Should().Equal("Error XMLESS9000: The generated C# name 'A_B_C' is used more than once. Rename one of the schema components that produce it. @ names.xsd(17,20)-(17,24) name");
        }

        [TestMethod]
        public void LocalNamesThatAreNotXmlNames_AndParticlesWithNoName_AreReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="1st" type="xs:string"/>
                        <xs:element type="xs:string"/>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute name="2nd" type="xs:string"/>
                      <xs:attribute type="xs:string"/>
                      <xs:attribute name="kept" type="xs:string"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "row.xsd");

            // An element or attribute in a complex type has a name or a ref (XML Schema Part 1, 3.3.3 and 3.2.3).
            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:element in 'Row' has no name. Add a name attribute. @ row.xsd(5,9)-(5,19) xs:element",
                "Warning XMLESS8101: The xs:attribute in 'Row' has no name. Add a name attribute. @ row.xsd(9,7)-(9,19) xs:attribute",
                "Error XMLESS8100: The schema name '1st' is not a valid XML name. Rename it. @ row.xsd(4,20)-(4,24) name",
                "Error XMLESS8100: The schema name '2nd' is not a valid XML name. Rename it. @ row.xsd(8,20)-(8,24) name");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  string? kept [" + S + ".XmlAttributeAttribute(\"kept\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void ReferencesToNamesThatAreNotXmlNames_AreReportedAtTheRef()
        {
            // The name of a reference is the value of its ref, which is where what is wrong with it is.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="1st"/>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute ref="2nd"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The element '1st' that 'Row' refers to is not in the schema. Declare a global element named '1st'. @ row.xsd(4,20)-(4,23) ref",
                "Error XMLESS8100: The schema name '1st' is not a valid XML name. Rename it. @ row.xsd(4,20)-(4,23) ref",
                "Warning XMLESS8101: The attribute '2nd' that a ref names is not in the schema. Declare a global attribute named '2nd'. @ row.xsd(7,20)-(7,23) ref",
                "Error XMLESS8100: The schema name '2nd' is not a valid XML name. Rename it. @ row.xsd(7,20)-(7,23) ref");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void SubstitutionGroupOnALocalElement_IsIgnored_AndIsReported()
        {
            // Only a global element can be a member of a substitution group (XML Schema Part 1, 3.3.3).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="contact" type="xs:string"/>
                  <xs:element name="Person">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="email" type="xs:string" substitutionGroup="contact"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "person.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The local element 'email' in 'Person' has a substitutionGroup. Move substitutionGroup to a global element declaration. @ person.xsd(5,50)-(5,67) substitutionGroup");
            declared.Should().Equal(
                "class " + G + "Person [" + S + ".XmlRootAttribute(\"Person\")]",
                "  required string email [" + S + ".XmlElementAttribute(\"email\", IsNullable = false)]",
                "class " + G + "PersonXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Person>]",
                "  " + S + ".XmlTypeInfo<" + G + "Person> Person");
        }

        [TestMethod]
        public void SubstitutesOfATypeThatDoesNotDeriveFromTheHead_AreReported_AndHeldAsObject()
        {
            // A schema may not say this (Substitution Group OK, XML Schema Part 1, 3.3.6): the type of each
            // substitute derives from that of the head. Each one that does not, of a named complex type or of a
            // simple type, is reported, and a value of any of the types must still have a member to go in.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Label">
                    <xs:sequence>
                      <xs:element name="Text" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="shape" type="Shape"/>
                  <xs:element name="label" type="Label" substitutionGroup="shape"/>
                  <xs:element name="tag" type="xs:string" substitutionGroup="shape"/>
                  <xs:element name="Page">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="shape"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "page.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The type of 'label' does not derive from 'Shape', the type of its substitution group head 'shape'. Derive it from 'Shape'. @ page.xsd(12,3)-(12,13) xs:element",
                "Warning XMLESS8101: The type of 'tag' does not derive from 'Shape', the type of its substitution group head 'shape'. Derive it from 'Shape'. @ page.xsd(13,3)-(13,13) xs:element");
            declared.Should().Equal(
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"shape\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Label [" + S + ".XmlRootAttribute(\"label\")]",
                "  required string Text [" + S + ".XmlElementAttribute(\"Text\", IsNullable = false)]",
                "class " + G + "Page [" + S + ".XmlRootAttribute(\"Page\")]",
                "  required object shape [" + S + ".XmlElementAttribute<" + G + "Shape>(\"shape\"), " + S + ".XmlElementAttribute<" + G + "Label>(\"label\"), " + S + ".XmlElementAttribute<System.String>(\"tag\")]",
                "class " + G + "PageXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Shape>, " + S + ".XmlSerializableAttribute<" + G + "Label>, " + S + ".XmlSerializableAttribute<" + G + "Page>]",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Label> Label",
                "  " + S + ".XmlTypeInfo<" + G + "Page> Page");
        }

        [TestMethod]
        public void QualifiedSchemaWithAnUnqualifiedElement_NamesTheNamespaceOfEachMember()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="urn:inv" elementFormDefault="qualified">
                  <xs:element name="Invoice">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Number" type="xs:string"/>
                        <xs:element name="Legacy" type="xs:string" form="unqualified"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = Generate(schema, "inv.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Invoice [" + S + ".XmlRootAttribute(\"Invoice\", Namespace = \"urn:inv\")]",
                "  required string Number [" + S + ".XmlElementAttribute(\"Number\", Namespace = \"urn:inv\", IsNullable = false)]",
                "  required string Legacy [" + S + ".XmlElementAttribute(\"Legacy\", Namespace = \"\", IsNullable = false)]",
                "class " + G + "InvXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Invoice>]",
                "  " + S + ".XmlTypeInfo<" + G + "Invoice> Invoice");
            Execute(schema, "inv.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<i:Invoice xmlns:i=\"urn:inv\"><i:Number>7</i:Number><Legacy>x</Legacy></i:Invoice>";
                        var context = new InvXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:inv" });
                        var read = XmlSerializer.Deserialize(document, context.Invoice)!;
                        return read.Number + "," + read.Legacy + "," + XmlSerializer.Serialize(read, context.Invoice);
                    }
                }
                """).Should().Be("7,x,<Invoice xmlns=\"urn:inv\"><Number>7</Number><Legacy xmlns=\"\">x</Legacy></Invoice>");
        }

        #endregion

        #region Private Methods

        internal static string Execute(string schema, string fileName, string source)
        {
            var (compilation, diagnostics, _) = GeneratorTestHost.Run(source, [new TestAdditionalText(fileName, schema)], null);
            diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error).Should().BeEmpty();
            var errors = compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).ToArray();
            errors.Should().BeEmpty(string.Join("\n", errors.Select(d => d.ToString())));
            using var stream = new System.IO.MemoryStream();
            var emit = compilation.Emit(stream);
            emit.Success.Should().BeTrue(string.Join("\n", emit.Diagnostics.Select(d => d.ToString())));
            stream.Position = 0;
            var loadContext = new System.Runtime.Loader.AssemblyLoadContext("Xsd" + fileName, isCollectible: true);
            try
            {
                var assembly = loadContext.LoadFromStream(stream);
                return (string)assembly.GetType("Use")!.GetMethod("Run")!.Invoke(null, null)!;
            }
            finally
            {
                loadContext.Unload();
            }
        }

        internal static (List<string> Declared, List<string> Diagnostics) Generate(string schema, string fileName)
        {
            AdditionalText[] files = [new TestAdditionalText(fileName, schema)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);
            var errors = compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).ToArray();
            errors.Should().BeEmpty(string.Join("\n", errors.Select(d => d.ToString())));
            return (XmlSerializerGeneratorTests.Declared(compilation, generated), GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files));
        }

        #endregion

    }

}