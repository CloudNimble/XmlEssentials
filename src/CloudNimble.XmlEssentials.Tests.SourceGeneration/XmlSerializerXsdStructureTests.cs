using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// What the XSD generator makes of the constructs that say which elements may appear and where: choices,
    /// groups that repeat, substitution groups, mixed content, element form, and default values.
    /// </summary>
    [TestClass]
    public class XmlSerializerXsdStructureTests
    {

        #region Fields

        private const string S = XmlSerializerXsdGeneratorTests.S;

        private const string G = "XmlEssentials.Generated.";

        private const string XsiType = S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType)";

        /// <summary>
        /// A schema with a substitution group, an abstract element with one substitute, a choice, a choice that
        /// repeats, a sequence that repeats, a type with mixed content, and default and fixed values.
        /// </summary>
        private const string PagesSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:p="urn:pages" targetNamespace="urn:pages" elementFormDefault="qualified">
              <xs:simpleType name="Tone">
                <xs:restriction base="xs:string">
                  <xs:enumeration value="warm"/>
                  <xs:enumeration value="cold"/>
                </xs:restriction>
              </xs:simpleType>
              <xs:complexType name="Shape">
                <xs:sequence>
                  <xs:element name="Name" type="xs:string"/>
                </xs:sequence>
              </xs:complexType>
              <xs:complexType name="Circle">
                <xs:complexContent>
                  <xs:extension base="p:Shape">
                    <xs:sequence>
                      <xs:element name="Radius" type="xs:int"/>
                    </xs:sequence>
                  </xs:extension>
                </xs:complexContent>
              </xs:complexType>
              <xs:complexType name="Square">
                <xs:complexContent>
                  <xs:extension base="p:Shape">
                    <xs:sequence>
                      <xs:element name="Side" type="xs:int"/>
                    </xs:sequence>
                  </xs:extension>
                </xs:complexContent>
              </xs:complexType>
              <xs:element name="shape" type="p:Shape"/>
              <xs:element name="circle" type="p:Circle" substitutionGroup="p:shape"/>
              <xs:element name="square" type="p:Square" substitutionGroup="p:shape"/>
              <xs:element name="token" type="xs:string" abstract="true"/>
              <xs:element name="word" type="xs:string" substitutionGroup="p:token"/>
              <xs:complexType name="Para" mixed="true">
                <xs:sequence>
                  <xs:element name="b" type="xs:string" minOccurs="0" maxOccurs="unbounded"/>
                </xs:sequence>
                <xs:attribute name="lang" type="xs:string"/>
              </xs:complexType>
              <xs:element name="page">
                <xs:complexType>
                  <xs:sequence>
                    <xs:element ref="p:shape" maxOccurs="unbounded"/>
                    <xs:element ref="p:token"/>
                    <xs:choice>
                      <xs:element name="Card" type="xs:string"/>
                      <xs:element name="Cash" type="xs:decimal"/>
                    </xs:choice>
                    <xs:choice maxOccurs="unbounded">
                      <xs:element name="Text" type="xs:string"/>
                      <xs:element name="Count" type="xs:int"/>
                      <xs:element name="Body" type="p:Para"/>
                    </xs:choice>
                    <xs:sequence maxOccurs="unbounded">
                      <xs:element name="Key" type="xs:string"/>
                      <xs:element name="Value" type="xs:int"/>
                    </xs:sequence>
                    <xs:element name="Tone" type="p:Tone" default="cold"/>
                    <xs:element name="Lead" type="p:Shape" minOccurs="0"/>
                  </xs:sequence>
                  <xs:attribute name="rev" type="xs:int" default="3"/>
                  <xs:attribute name="title" type="xs:string" fixed="x"/>
                  <xs:attribute name="ratio" type="xs:double" default="INF"/>
                  <xs:attribute name="when" type="xs:date" default="2020-01-01"/>
                  <xs:attribute name="big" type="xs:unsignedLong" default="7"/>
                  <xs:attribute name="on" type="xs:boolean" default="1"/>
                  <xs:attribute name="price" type="xs:decimal" default="1.50"/>
                  <xs:attribute name="bad" type="xs:int" default="x"/>
                  <xs:attribute name="small" type="xs:float" default="0.5"/>
                  <xs:attribute name="wide" type="xs:long" default="-9"/>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """;

        /// <summary>
        /// A schema where elements that may stand in one place have one type: a choice of two text elements, a
        /// sequence that repeats with two text elements and a group inside it, a choice of two elements of one
        /// complex type, and a substitution group of text elements. It also has what stays as members of their
        /// own: a choice with an element that repeats, and a group that repeats around a wildcard.
        /// </summary>
        private const string BoxSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
              <xs:element name="item" type="xs:string"/>
              <xs:element name="thing" type="xs:string" substitutionGroup="item"/>
              <xs:complexType name="Address">
                <xs:sequence>
                  <xs:element name="City" type="xs:string"/>
                </xs:sequence>
              </xs:complexType>
              <xs:group name="Counted">
                <xs:sequence>
                  <xs:element name="Count" type="xs:int"/>
                </xs:sequence>
              </xs:group>
              <xs:element name="Box">
                <xs:complexType>
                  <xs:sequence>
                    <xs:choice>
                      <xs:element name="Home" type="xs:string"/>
                      <xs:element name="Work" type="xs:string"/>
                    </xs:choice>
                    <xs:sequence maxOccurs="unbounded">
                      <xs:element name="Key" type="xs:string"/>
                      <xs:element name="Value" type="xs:string"/>
                      <xs:group ref="Counted"/>
                    </xs:sequence>
                    <xs:choice>
                      <xs:element name="BillTo" type="Address"/>
                      <xs:element name="ShipTo" type="Address"/>
                    </xs:choice>
                    <xs:choice>
                      <xs:element name="Many" type="xs:int" maxOccurs="unbounded"/>
                      <xs:element name="One" type="xs:string"/>
                    </xs:choice>
                    <xs:choice>
                      <xs:element name="Only" type="xs:int"/>
                    </xs:choice>
                    <xs:element ref="item"/>
                    <xs:sequence minOccurs="0" maxOccurs="unbounded">
                      <xs:element name="Left" type="xs:string"/>
                      <xs:any/>
                    </xs:sequence>
                  </xs:sequence>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """;

        /// <summary>
        /// A schema with a target namespace whose local elements are in no namespace, as they are when the schema
        /// does not say <c>elementFormDefault="qualified"</c>.
        /// </summary>
        private const string FormsSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:f="urn:f" targetNamespace="urn:f">
              <xs:element name="Note" type="xs:string"/>
              <xs:attribute name="code" type="xs:string"/>
              <xs:element name="Order">
                <xs:complexType>
                  <xs:sequence>
                    <xs:element name="Id" type="xs:int"/>
                    <xs:element name="Line" maxOccurs="unbounded">
                      <xs:complexType>
                        <xs:sequence>
                          <xs:element name="Sku" type="xs:string"/>
                        </xs:sequence>
                      </xs:complexType>
                    </xs:element>
                    <xs:element name="Tags">
                      <xs:complexType>
                        <xs:sequence>
                          <xs:element name="Tag" type="xs:string" maxOccurs="unbounded"/>
                        </xs:sequence>
                      </xs:complexType>
                    </xs:element>
                    <xs:element ref="f:Note"/>
                    <xs:element name="Q" type="xs:string" form="qualified"/>
                    <xs:choice>
                      <xs:element name="A" type="xs:string"/>
                      <xs:element name="B" type="xs:int" form="qualified"/>
                    </xs:choice>
                  </xs:sequence>
                  <xs:attribute ref="f:code"/>
                  <xs:attribute name="mark" type="xs:string" form="qualified"/>
                  <xs:attribute name="plain" type="xs:string"/>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void PagesSchema_DeclaresOneMemberForAChoiceARepeatingGroupAndASubstitutionGroup()
        {
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(PagesSchema, "pages.xsd");

            diagnostics.Should().Equal(
                "Info XMLESS9200: The default value '2020-01-01' of 'when' is not applied to the generated member. @ pages.xsd(65,47)-(65,54) default",
                "Info XMLESS9200: The default value 'x' of 'bad' is not applied to the generated member. @ pages.xsd(69,45)-(69,52) default");
            declared.Should().Equal(
                "enum " + G + "Tone",
                "  warm",
                "  cold",
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"shape\", Namespace = \"urn:pages\"), " + S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType), " + S + ".XmlDerivedTypeAttribute<" + G + "Circle>(\"Circle\"), " + S + ".XmlDerivedTypeAttribute<" + G + "Square>(\"Square\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Circle : Shape [" + S + ".XmlRootAttribute(\"circle\", Namespace = \"urn:pages\")]",
                "  required int Radius",
                "class " + G + "Square : Shape [" + S + ".XmlRootAttribute(\"square\", Namespace = \"urn:pages\")]",
                "  required int Side",
                "class " + G + "page [" + S + ".XmlRootAttribute(\"page\", Namespace = \"urn:pages\")]",
                "  int rev [" + S + ".XmlAttributeAttribute(\"rev\")]",
                "  string title [" + S + ".XmlAttributeAttribute(\"title\")]",
                "  double ratio [" + S + ".XmlAttributeAttribute(\"ratio\")]",
                "  System.DateOnly? when [" + S + ".XmlAttributeAttribute(\"when\")]",
                "  ulong big [" + S + ".XmlAttributeAttribute(\"big\")]",
                "  bool on [" + S + ".XmlAttributeAttribute(\"on\")]",
                "  decimal price [" + S + ".XmlAttributeAttribute(\"price\")]",
                "  int? bad [" + S + ".XmlAttributeAttribute(\"bad\")]",
                "  float small [" + S + ".XmlAttributeAttribute(\"small\")]",
                "  long wide [" + S + ".XmlAttributeAttribute(\"wide\")]",
                "  required System.Collections.Generic.List<" + G + "Shape> shape [" + S + ".XmlElementAttribute<" + G + "Shape>(\"shape\"), " + S + ".XmlElementAttribute<" + G + "Circle>(\"circle\"), " + S + ".XmlElementAttribute<" + G + "Square>(\"square\")]",
                "  required string token [" + S + ".XmlElementAttribute<System.String>(\"word\")]",
                "  required object Item [" + S + ".XmlElementAttribute<System.String>(\"Card\"), " + S + ".XmlElementAttribute<System.Decimal>(\"Cash\")]",
                "  required System.Collections.Generic.List<object> Items [" + S + ".XmlElementAttribute<System.String>(\"Text\"), " + S + ".XmlElementAttribute<System.Int32>(\"Count\"), " + S + ".XmlElementAttribute<" + G + "Para>(\"Body\")]",
                "  required System.Collections.Generic.List<object> Items2 [" + S + ".XmlElementAttribute<System.String>(\"Key\"), " + S + ".XmlElementAttribute<System.Int32>(\"Value\")]",
                "  required " + G + "Tone Tone",
                "  " + G + "Shape? Lead [" + S + ".XmlElementAttribute(\"Lead\", IsNullable = false)]",
                "class " + G + "Para [" + S + ".XmlRootAttribute(\"Para\", Namespace = \"urn:pages\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\")]",
                "  System.Collections.Generic.List<" + S + ".XmlMixedContentItem> Content [" + S + ".XmlMixedAttribute]",
                "class " + G + "PagesXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Tone>, " + S + ".XmlSerializableAttribute<" + G + "Shape>, " + S + ".XmlSerializableAttribute<" + G + "Circle>, " + S + ".XmlSerializableAttribute<" + G + "Square>, " + S + ".XmlSerializableAttribute<" + G + "page>, " + S + ".XmlSerializableAttribute<" + G + "Para>, " + S + ".XmlSerializableAttribute<" + S + ".XmlMixedText>]",
                "  " + S + ".XmlTypeInfo<" + G + "Tone> Tone",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Circle> Circle",
                "  " + S + ".XmlTypeInfo<" + G + "Square> Square",
                "  " + S + ".XmlTypeInfo<" + G + "page> page",
                "  " + S + ".XmlTypeInfo<" + G + "Para> Para",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlMixedText> XmlMixedText");
        }

        [TestMethod]
        public void PagesSchema_ReadsASchemaValidDocument_KeepsItsOrder_AndWritesItBack_AsReflectionDoes()
        {
            XmlSerializerXsdMappingTests.Execute(PagesSchema, "pages.xsd", """
                using System;
                using System.Diagnostics.CodeAnalysis;
                using System.Globalization;
                using System.Linq;
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                namespace XmlEssentials.Generated
                {
                    // The elements of page are required, so its initial values show through a constructor that sets them.
                    public partial class page
                    {
                        public page()
                        {
                        }

                        [SetsRequiredMembers]
                        public page(bool initial)
                        {
                        }
                    }
                }

                public static class Use
                {
                    // Numbers are shown in the invariant culture, so the result is the same on every machine.
                    private static string Join(params object?[] values)
                    {
                        return string.Join("|", values.Select(static value => Convert.ToString(value, CultureInfo.InvariantCulture)));
                    }

                    private static string Show(object value)
                    {
                        return value switch
                        {
                            Circle circle => "circle(" + circle.Name + "," + circle.Radius + ")",
                            Square square => "square(" + square.Name + "," + square.Side + ")",
                            Shape shape => "shape(" + shape.Name + ")",
                            Para para => "para[" + para.lang + ":" + string.Join("", para.Content!.Select(item => item is XmlMixedText text ? text.Text : "<" + ((XmlMixedElement)item).Element.LocalName + ">")) + "]",
                            _ => value.GetType().Name + ":" + Convert.ToString(value, CultureInfo.InvariantCulture),
                        };
                    }

                    public static string Run()
                    {
                        const string document =
                            "<p:page xmlns:p=\"urn:pages\" rev=\"4\">" +
                            "<p:circle><p:Name>c</p:Name><p:Radius>1</p:Radius></p:circle><p:shape><p:Name>s</p:Name></p:shape><p:square><p:Name>q</p:Name><p:Side>2</p:Side></p:square>" +
                            "<p:word>w</p:word>" +
                            "<p:Cash>2.5</p:Cash>" +
                            "<p:Text>a</p:Text><p:Body lang=\"en\">one <p:b>two</p:b> three</p:Body><p:Count>5</p:Count><p:Text>b</p:Text>" +
                            "<p:Key>k1</p:Key><p:Value>1</p:Value><p:Key>k2</p:Key><p:Value>2</p:Value>" +
                            "<p:Tone>warm</p:Tone>" +
                            "</p:page>";
                        var options = new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:pages" };
                        var context = new PagesXmlContext(options);
                        var read = XmlSerializer.Deserialize(document, context.page)!;
                        var shown = Join(
                            read.rev, read.title, read.ratio, read.when?.ToString(CultureInfo.InvariantCulture) ?? "null", read.big, read.on, read.price, read.bad?.ToString(CultureInfo.InvariantCulture) ?? "null", read.small, read.wide,
                            string.Join(",", read.shape!.Select(Show)), read.token, Show(read.Item!),
                            string.Join(",", read.Items!.Select(Show)), string.Join(",", read.Items2!.Select(Show)), read.Tone, read.Lead is null);
                        var written = XmlSerializer.Serialize(read, context.page);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:pages" });
                        var again = XmlSerializer.Serialize(XmlSerializer.Deserialize(written, context.page)!, context.page);
                        var fresh = new page(true);
                        return shown + "\n" + written + "\n" + (written == reflected ? "same" : "reflection: " + reflected) + "\n" + (written == again ? "stable" : "again: " + again)
                            + "\n" + Join(fresh.rev, fresh.title, fresh.ratio, fresh.big, fresh.on, fresh.price, fresh.small, fresh.wide, fresh.Tone);
                    }
                }
                """).Should().Be(
                    "4|x|Infinity|null|7|True|1.50|null|0.5|-9|circle(c,1),shape(s),square(q,2)|w|Decimal:2.5|String:a,para[en:one <b> three],Int32:5,String:b|String:k1,Int32:1,String:k2,Int32:2|warm|True\n" +
                    "<page xmlns=\"urn:pages\" rev=\"4\" title=\"x\" ratio=\"INF\" big=\"7\" on=\"true\" price=\"1.50\" small=\"0.5\" wide=\"-9\"><circle><Name>c</Name><Radius>1</Radius></circle><shape><Name>s</Name></shape><square><Name>q</Name><Side>2</Side></square><word>w</word><Cash>2.5</Cash><Text>a</Text><Body lang=\"en\">one <p:b xmlns:p=\"urn:pages\">two</p:b> three</Body><Count>5</Count><Text>b</Text><Key>k1</Key><Value>1</Value><Key>k2</Key><Value>2</Value><Tone>warm</Tone></page>\n" +
                    "same\n" +
                    "stable\n" +
                    "3|x|Infinity|7|True|1.50|0.5|-9|cold");
        }

        [TestMethod]
        public void ElementsOfOneType_ShareAMemberThatHoldsNamedValues()
        {
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(BoxSchema, "box.xsd");

            diagnostics.Should().Equal(
                "Info XMLESS9200: The xs:choice in 'Box' is generated as optional members. @ box.xsd(29,9)-(29,18) xs:choice",
                "Warning XMLESS9100: The repeating xs:sequence in 'Box' is generated as one list per element, so their order is not kept. @ box.xsd(37,35)-(37,44) maxOccurs");
            declared.Should().Equal(
                "class " + G + "Box [" + S + ".XmlRootAttribute(\"Box\")]",
                "  required " + S + ".XmlNamedValue Item [" + S + ".XmlElementAttribute<System.String>(\"Home\"), " + S + ".XmlElementAttribute<System.String>(\"Work\")]",
                "  required System.Collections.Generic.List<" + S + ".XmlNamedValue> Items [" + S + ".XmlElementAttribute<System.String>(\"Key\"), " + S + ".XmlElementAttribute<System.String>(\"Value\"), " + S + ".XmlElementAttribute<System.Int32>(\"Count\")]",
                "  required " + S + ".XmlNamedValue Item2 [" + S + ".XmlElementAttribute<" + G + "Address>(\"BillTo\"), " + S + ".XmlElementAttribute<" + G + "Address>(\"ShipTo\")]",
                "  System.Collections.Generic.List<int> Many",
                "  string? One [" + S + ".XmlElementAttribute(\"One\", IsNullable = false)]",
                "  required int Only",
                "  required " + S + ".XmlNamedValue item [" + S + ".XmlElementAttribute<System.String>(\"item\"), " + S + ".XmlElementAttribute<System.String>(\"thing\")]",
                "  System.Collections.Generic.List<string> Left",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "Address [" + S + ".XmlRootAttribute(\"Address\")]",
                "  required string City [" + S + ".XmlElementAttribute(\"City\", IsNullable = false)]",
                "class " + G + "BoxXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Box>, " + S + ".XmlSerializableAttribute<" + G + "Address>, " + S + ".XmlSerializableAttribute<" + S + ".XmlNamedValue>]",
                "  " + S + ".XmlTypeInfo<" + G + "Box> Box",
                "  " + S + ".XmlTypeInfo<" + G + "Address> Address",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlNamedValue> XmlNamedValue");
        }

        [TestMethod]
        public void ElementsOfOneType_AreReadAndWrittenByName_InTheOrderOfTheDocument_AsReflectionDoes()
        {
            XmlSerializerXsdMappingTests.Execute(BoxSchema, "box.xsd", """
                using System;
                using System.Linq;
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private static string Show(XmlNamedValue named)
                    {
                        return named.Name + "=" + (named.Value is Address address ? "address(" + address.City + ")" : named.Value);
                    }

                    public static string Run()
                    {
                        // Work and Home are both text, and so are Key and Value. The element name is what tells them apart.
                        const string document =
                            "<Box><Work>w</Work>" +
                            "<Key>k1</Key><Value>v1</Value><Count>1</Count><Key>k2</Key><Value>v2</Value><Count>2</Count>" +
                            "<ShipTo><City>Paris</City></ShipTo><Many>7</Many><Only>3</Only><thing>t</thing></Box>";
                        var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
                        var context = new BoxXmlContext(options);
                        var read = XmlSerializer.Deserialize(document, context.Box)!;
                        var shown = string.Join("|", Show(read.Item!), string.Join(",", read.Items!.Select(Show)), Show(read.Item2!), read.Many![0], read.Only, Show(read.item!));
                        var written = XmlSerializer.Serialize(read, context.Box);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true });

                        // A value made in code names its element the same way.
                        var made = new Box
                        {
                            Item = new XmlNamedValue("Home", "h"),
                            Items = [new XmlNamedValue("Value", "v"), new XmlNamedValue("Key", "k")],
                            Item2 = new XmlNamedValue("BillTo", new Address { City = "Rome" }),
                            Only = 1,
                            item = new XmlNamedValue("item", "i"),
                        };
                        return shown + "\n" + (written == document ? "identical" : written) + "\n" + (written == reflected ? "same" : "reflection: " + reflected)
                            + "\n" + XmlSerializer.Serialize(made, context.Box);
                    }
                }
                """).Should().Be(
                    "Work=w|Key=k1,Value=v1,Count=1,Key=k2,Value=v2,Count=2|ShipTo=address(Paris)|7|3|thing=t\n" +
                    "identical\n" +
                    "same\n" +
                    "<Box><Home>h</Home><Value>v</Value><Key>k</Key><BillTo><City>Rome</City></BillTo><Only>1</Only><item>i</item></Box>");
        }

        [TestMethod]
        public void FormsSchema_PutsLocalElementsInNoNamespace_AndGlobalOnesInTheTargetNamespace()
        {
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(FormsSchema, "forms.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Order_Line [" + S + ".XmlRootAttribute(\"Line\", Namespace = \"urn:f\")]",
                "  required string Sku [" + S + ".XmlElementAttribute(\"Sku\", Namespace = \"\", IsNullable = false)]",
                "class " + G + "Order [" + S + ".XmlRootAttribute(\"Order\", Namespace = \"urn:f\")]",
                "  string? code [" + S + ".XmlAttributeAttribute(\"code\", Namespace = \"urn:f\")]",
                "  string? mark [" + S + ".XmlAttributeAttribute(\"mark\", Namespace = \"urn:f\")]",
                "  string? plain [" + S + ".XmlAttributeAttribute(\"plain\")]",
                "  required int Id [" + S + ".XmlElementAttribute(\"Id\", Namespace = \"\")]",
                "  required System.Collections.Generic.List<" + G + "Order_Line> Line [" + S + ".XmlElementAttribute(\"Line\", Namespace = \"\")]",
                "  required System.Collections.Generic.List<string> Tags [" + S + ".XmlArrayAttribute(\"Tags\", Namespace = \"\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Tag\", Namespace = \"\")]",
                "  required string Note [" + S + ".XmlElementAttribute(\"Note\", Namespace = \"urn:f\", IsNullable = false)]",
                "  required string Q [" + S + ".XmlElementAttribute(\"Q\", Namespace = \"urn:f\", IsNullable = false)]",
                "  required object Item [" + S + ".XmlElementAttribute<System.String>(\"A\", Namespace = \"\"), " + S + ".XmlElementAttribute<System.Int32>(\"B\", Namespace = \"urn:f\")]",
                "class " + G + "FormsXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Order_Line>, " + S + ".XmlSerializableAttribute<" + G + "Order>]",
                "  " + S + ".XmlTypeInfo<" + G + "Order_Line> Order_Line",
                "  " + S + ".XmlTypeInfo<" + G + "Order> Order");
        }

        [TestMethod]
        public void FormsSchema_ReadsASchemaValidDocument_AndWritesItBack_AsReflectionDoes()
        {
            XmlSerializerXsdMappingTests.Execute(FormsSchema, "forms.xsd", """
                using System;
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        // The local elements are in no namespace. The document element, the element that is
                        // referred to, and what says form="qualified" are in the target namespace.
                        const string document =
                            "<f:Order xmlns:f=\"urn:f\" f:code=\"c\" f:mark=\"m\" plain=\"p\">" +
                            "<Id>1</Id><Line><Sku>a</Sku></Line><Line><Sku>b</Sku></Line><Tags><Tag>t</Tag></Tags>" +
                            "<f:Note>n</f:Note><f:Q>q</f:Q><f:B>7</f:B></f:Order>";
                        var options = new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:f" };
                        var context = new FormsXmlContext(options);
                        var read = XmlSerializer.Deserialize(document, context.Order)!;
                        var shown = string.Join("|", read.code, read.mark, read.plain, read.Id, read.Line!.Count, read.Line[1].Sku, string.Join(",", read.Tags!), read.Note, read.Q, read.Item);
                        var written = XmlSerializer.Serialize(read, context.Order);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:f" });
                        var again = XmlSerializer.Serialize(XmlSerializer.Deserialize(written, context.Order)!, context.Order);

                        // The same elements in the target namespace are other elements, which this type does not have,
                        // so the elements the schema requires are missing.
                        string qualified;
                        try
                        {
                            XmlSerializer.Deserialize("<Order xmlns=\"urn:f\"><Id>1</Id><Note>n</Note></Order>", context.Order);
                            qualified = "read";
                        }
                        catch (XmlException ex)
                        {
                            qualified = ex.Message;
                        }

                        return shown + "\n" + written + "\n" + (written == reflected ? "same" : "reflection: " + reflected) + "\n" + (written == again ? "stable" : "again: " + again)
                            + "\n" + qualified;
                    }
                }
                """).Should().Be(
                    "c|m|p|1|2|b|t|n|q|7\n" +
                    "<Order xmlns=\"urn:f\" xmlns:ns1=\"urn:f\" ns1:code=\"c\" ns1:mark=\"m\" plain=\"p\"><Id xmlns=\"\">1</Id><Line xmlns=\"\"><Sku>a</Sku></Line><Line xmlns=\"\"><Sku>b</Sku></Line><Tags xmlns=\"\"><Tag>t</Tag></Tags><Note>n</Note><Q>q</Q><B>7</B></Order>\n" +
                    "same\n" +
                    "stable\n" +
                    "The required member 'Id' is missing. Path: /Order | LineNumber: 1 | BytePositionInLine: 54.");
        }

        [TestMethod]
        public void SubstitutionGroup_AValueOfATypeDerivedFromASubstitute_IsWrittenUnderItsElementWithXsiType()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:w="urn:w" targetNamespace="urn:w" elementFormDefault="qualified">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Circle">
                    <xs:complexContent>
                      <xs:extension base="w:Shape">
                        <xs:sequence>
                          <xs:element name="Radius" type="xs:int"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="Wheel">
                    <xs:complexContent>
                      <xs:extension base="w:Circle">
                        <xs:sequence>
                          <xs:element name="Spokes" type="xs:int"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:element name="shape" type="w:Shape"/>
                  <xs:element name="circle" type="w:Circle" substitutionGroup="w:shape"/>
                  <xs:element name="page">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="w:shape" maxOccurs="unbounded"/>
                        <xs:element name="Shapes">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element ref="w:shape" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            XmlSerializerXsdMappingTests.Execute(schema, "wheels.xsd", """
                using System.Linq;
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        // A wheel is a circle, so it stands where a circle may, and says what it is with xsi:type. It
                        // is written under the nearest element that allows it, which is circle.
                        const string document =
                            "<w:page xmlns:w=\"urn:w\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
                            "<w:circle xsi:type=\"w:Wheel\"><w:Name>a</w:Name><w:Radius>1</w:Radius><w:Spokes>9</w:Spokes></w:circle>" +
                            "<w:shape><w:Name>b</w:Name></w:shape>" +
                            "<w:Shapes><w:circle><w:Name>c</w:Name><w:Radius>2</w:Radius></w:circle><w:shape xsi:type=\"w:Wheel\"><w:Name>d</w:Name><w:Radius>3</w:Radius><w:Spokes>4</w:Spokes></w:shape></w:Shapes>" +
                            "</w:page>";
                        var options = new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:w" };
                        var context = new WheelsXmlContext(options);
                        var read = XmlSerializer.Deserialize(document, context.page)!;
                        var written = XmlSerializer.Serialize(read, context.page);
                        var reflected = XmlSerializer.Serialize(read, new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultNamespace = "urn:w" });
                        return string.Join(",", read.shape!.Select(s => s.GetType().Name)) + "|" + string.Join(",", read.Shapes!.shape!.Select(s => s.GetType().Name))
                            + "\n" + written + "\n" + (written == reflected ? "same" : "reflection: " + reflected);
                    }
                }
                """).Should().Be(
                    "Wheel,Shape|Circle,Wheel\n" +
                    "<page xmlns=\"urn:w\"><circle xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"Wheel\"><Name>a</Name><Radius>1</Radius><Spokes>9</Spokes></circle>" +
                    "<shape><Name>b</Name></shape>" +
                    "<Shapes><circle><Name>c</Name><Radius>2</Radius></circle><circle xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"Wheel\"><Name>d</Name><Radius>3</Radius><Spokes>4</Spokes></circle></Shapes></page>\n" +
                    "same");
        }

        [TestMethod]
        public void NamesTheGeneratorMakesUp_GiveWayToTheNamesOfTheSchema()
        {
            // A choice has no name in a schema, so its member is called Item. The schema may use that name itself,
            // in the type or in the type it extends.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Base">
                    <xs:sequence>
                      <xs:choice>
                        <xs:element name="A" type="xs:string"/>
                        <xs:element name="B" type="xs:int"/>
                      </xs:choice>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Derived">
                    <xs:complexContent>
                      <xs:extension base="Base">
                        <xs:sequence>
                          <xs:choice>
                            <xs:element name="C" type="xs:string"/>
                            <xs:element name="D" type="xs:int"/>
                          </xs:choice>
                          <xs:element name="Item2" type="xs:string"/>
                          <xs:choice maxOccurs="unbounded">
                            <xs:element name="E" type="xs:string"/>
                            <xs:element name="F" type="xs:int"/>
                          </xs:choice>
                          <xs:element name="Items" type="xs:string"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "names.xsd");

            diagnostics.Should().BeEmpty();
            declared.Where(line => line.StartsWith(' ') && !line.Contains("XmlTypeInfo")).Select(line => line.Split('[')[0].TrimEnd()).Should().Equal(
                "  required object Item",
                "  required object Item3",
                "  required string Item2",
                "  required System.Collections.Generic.List<object> Items2",
                "  required string Items");
        }

        [TestMethod]
        public void GroupThatRepeatsAroundOneElement_IsAListOfThatElement_AndIsNotReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Bag">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:choice minOccurs="0" maxOccurs="unbounded">
                          <xs:element name="Entry" type="xs:string"/>
                        </xs:choice>
                        <xs:sequence maxOccurs="unbounded">
                          <xs:element name="Row" type="xs:int"/>
                        </xs:sequence>
                        <xs:element name="Tags">
                          <xs:complexType>
                            <xs:sequence minOccurs="0" maxOccurs="unbounded">
                              <xs:element name="Tag" type="xs:string"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                        <xs:element name="Marks">
                          <xs:complexType>
                            <xs:choice maxOccurs="unbounded">
                              <xs:element name="Mark" type="xs:int"/>
                            </xs:choice>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "bag.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Bag [" + S + ".XmlRootAttribute(\"Bag\")]",
                "  System.Collections.Generic.List<string> Entry",
                "  required System.Collections.Generic.List<int> Row",
                "  required System.Collections.Generic.List<string> Tags [" + S + ".XmlArrayAttribute(\"Tags\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Tag\")]",
                "  required System.Collections.Generic.List<int> Marks [" + S + ".XmlArrayAttribute(\"Marks\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Mark\")]",
                "class " + G + "BagXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Bag>]",
                "  " + S + ".XmlTypeInfo<" + G + "Bag> Bag");
        }

        [TestMethod]
        public void ChoiceOfElementsOfDerivedTypes_IsOneMemberOfTheirNearestCommonBase()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Polygon">
                    <xs:complexContent>
                      <xs:extension base="Shape">
                        <xs:sequence>
                          <xs:element name="Sides" type="xs:int"/>
                        </xs:sequence>
                      </xs:extension>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="Square">
                    <xs:complexContent>
                      <xs:extension base="Polygon"/>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:complexType name="Triangle">
                    <xs:complexContent>
                      <xs:extension base="Polygon"/>
                    </xs:complexContent>
                  </xs:complexType>
                  <xs:element name="Drawing">
                    <xs:complexType>
                      <xs:choice>
                        <xs:element name="square" type="Square"/>
                        <xs:element name="triangle" type="Triangle"/>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "drawing.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Drawing [" + S + ".XmlRootAttribute(\"Drawing\")]",
                "  required " + G + "Polygon Item [" + S + ".XmlElementAttribute<" + G + "Square>(\"square\"), " + S + ".XmlElementAttribute<" + G + "Triangle>(\"triangle\")]",
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"Shape\"), " + XsiType + ", " + S + ".XmlDerivedTypeAttribute<" + G + "Polygon>(\"Polygon\"), " + S + ".XmlDerivedTypeAttribute<" + G + "Square>(\"Square\"), " + S + ".XmlDerivedTypeAttribute<" + G + "Triangle>(\"Triangle\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Polygon : Shape [" + S + ".XmlRootAttribute(\"Polygon\"), " + XsiType + ", " + S + ".XmlDerivedTypeAttribute<" + G + "Square>(\"Square\"), " + S + ".XmlDerivedTypeAttribute<" + G + "Triangle>(\"Triangle\")]",
                "  required int Sides",
                "class " + G + "Square : Polygon [" + S + ".XmlRootAttribute(\"Square\")]",
                "class " + G + "Triangle : Polygon [" + S + ".XmlRootAttribute(\"Triangle\")]",
                "class " + G + "DrawingXmlContext : XmlSerializerContext [" + string.Join(", ", new[] { "Drawing", "Shape", "Polygon", "Square", "Triangle" }.Select(name => S + ".XmlSerializableAttribute<" + G + name + ">")) + "]",
                "  " + S + ".XmlTypeInfo<" + G + "Drawing> Drawing",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Polygon> Polygon",
                "  " + S + ".XmlTypeInfo<" + G + "Square> Square",
                "  " + S + ".XmlTypeInfo<" + G + "Triangle> Triangle");
            XmlSerializerXsdMappingTests.Execute(schema, "drawing.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Drawing><triangle><Name>t</Name><Sides>3</Sides></triangle></Drawing>";
                        var context = new DrawingXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Drawing)!;
                        return read.Item!.GetType().Name + "," + read.Item.Sides + "," + (XmlSerializer.Serialize(read, context.Drawing) == document);
                    }
                }
                """).Should().Be("Triangle,3,True");
        }

        [TestMethod]
        public void ChoiceOfElementsWithNoCommonBase_IsOneMemberOfTypeObject()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Card">
                    <xs:sequence>
                      <xs:element name="Number" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:complexType name="Transfer">
                    <xs:sequence>
                      <xs:element name="Iban" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="Payment">
                    <xs:complexType>
                      <xs:choice>
                        <xs:element name="card" type="Card"/>
                        <xs:element name="transfer" type="Transfer"/>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "payment.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Payment [" + S + ".XmlRootAttribute(\"Payment\")]",
                "  required object Item [" + S + ".XmlElementAttribute<" + G + "Card>(\"card\"), " + S + ".XmlElementAttribute<" + G + "Transfer>(\"transfer\")]",
                "class " + G + "Card [" + S + ".XmlRootAttribute(\"Card\")]",
                "  required string Number [" + S + ".XmlElementAttribute(\"Number\", IsNullable = false)]",
                "class " + G + "Transfer [" + S + ".XmlRootAttribute(\"Transfer\")]",
                "  required string Iban [" + S + ".XmlElementAttribute(\"Iban\", IsNullable = false)]",
                "class " + G + "PaymentXmlContext : XmlSerializerContext [" + string.Join(", ", new[] { "Payment", "Card", "Transfer" }.Select(name => S + ".XmlSerializableAttribute<" + G + name + ">")) + "]",
                "  " + S + ".XmlTypeInfo<" + G + "Payment> Payment",
                "  " + S + ".XmlTypeInfo<" + G + "Card> Card",
                "  " + S + ".XmlTypeInfo<" + G + "Transfer> Transfer");
            XmlSerializerXsdMappingTests.Execute(schema, "payment.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Payment><transfer><Iban>DE00</Iban></transfer></Payment>";
                        var context = new PaymentXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Payment)!;
                        return ((Transfer)read.Item!).Iban + "," + (XmlSerializer.Serialize(read, context.Payment) == document);
                    }
                }
                """).Should().Be("DE00,True");
        }

        [TestMethod]
        public void ChoiceThatNamesTheHeadOfASubstitutionGroup_HoldsEachElementThatMayStandForIt()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="contact" type="xs:string"/>
                  <xs:element name="email" type="xs:string" substitutionGroup="contact"/>
                  <xs:element name="phone" type="xs:int" substitutionGroup="contact"/>
                  <xs:element name="Person">
                    <xs:complexType>
                      <xs:choice>
                        <xs:element ref="contact"/>
                        <xs:element name="none" type="xs:boolean"/>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "person.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Person [" + S + ".XmlRootAttribute(\"Person\")]",
                "  required " + S + ".XmlNamedValue Item [" + S + ".XmlElementAttribute<System.String>(\"contact\"), " + S + ".XmlElementAttribute<System.String>(\"email\"), " + S + ".XmlElementAttribute<System.Int32>(\"phone\"), " + S + ".XmlElementAttribute<System.Boolean>(\"none\")]",
                "class " + G + "PersonXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Person>, " + S + ".XmlSerializableAttribute<" + S + ".XmlNamedValue>]",
                "  " + S + ".XmlTypeInfo<" + G + "Person> Person",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlNamedValue> XmlNamedValue");
        }

        [TestMethod]
        public void RepeatingSequenceThatNamesAnElementTwice_HasOneAlternativeForIt()
        {
            // The schema may name one element twice in a content model when both have one type (Element
            // Declarations Consistent, XML Schema Part 1, 3.8.6).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Log">
                    <xs:complexType>
                      <xs:sequence maxOccurs="unbounded">
                        <xs:element name="at" type="xs:dateTime"/>
                        <xs:element name="text" type="xs:string"/>
                        <xs:element name="at" type="xs:dateTime" minOccurs="0"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "log.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Log [" + S + ".XmlRootAttribute(\"Log\")]",
                "  required System.Collections.Generic.List<object> Items [" + S + ".XmlElementAttribute<System.DateTime>(\"at\"), " + S + ".XmlElementAttribute<System.String>(\"text\")]",
                "class " + G + "LogXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Log>]",
                "  " + S + ".XmlTypeInfo<" + G + "Log> Log");
        }

        [TestMethod]
        public void RepeatingSequenceThatGivesAnElementTwoTypes_IsMappedAsMembersThatEachRepeat_AndIsReported()
        {
            // No schema may give one element name two types in a content model (Element Declarations Consistent),
            // so a name would not say which type a value has.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Log">
                    <xs:complexType>
                      <xs:sequence maxOccurs="unbounded">
                        <xs:element name="at" type="xs:dateTime"/>
                        <xs:element name="text" type="xs:string"/>
                        <xs:element name="at" type="xs:int"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "log.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS9100: The repeating xs:sequence in 'Log' is generated as one list per element, so their order is not kept. @ log.xsd(3,19)-(3,28) maxOccurs",
                "Error XMLESS9000: The generated C# name 'Log.at' is used more than once. Rename one of the schema components that produce it. @ log.xsd(2,5)-(2,19) xs:complexType");
            declared.Should().Equal(
                "class " + G + "Log [" + S + ".XmlRootAttribute(\"Log\")]",
                "  required System.Collections.Generic.List<System.DateTime> at",
                "  required System.Collections.Generic.List<string> text",
                "class " + G + "LogXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Log>]",
                "  " + S + ".XmlTypeInfo<" + G + "Log> Log");
        }

        [TestMethod]
        public void ChoiceWithASequenceAmongItsAlternatives_IsMappedAsOptionalMembers_AndIsReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Name">
                    <xs:complexType>
                      <xs:choice>
                        <xs:element name="Full" type="xs:string"/>
                        <xs:sequence>
                          <xs:element name="Given" type="xs:string"/>
                          <xs:element name="Family" type="xs:string"/>
                        </xs:sequence>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "name.xsd");

            diagnostics.Should().Equal("Info XMLESS9200: The xs:choice in 'Name' is generated as optional members. @ name.xsd(3,7)-(3,16) xs:choice");
            declared.Should().Equal(
                "class " + G + "Name [" + S + ".XmlRootAttribute(\"Name\")]",
                "  string? Full [" + S + ".XmlElementAttribute(\"Full\", IsNullable = false)]",
                "  string? Given [" + S + ".XmlElementAttribute(\"Given\", IsNullable = false)]",
                "  string? Family [" + S + ".XmlElementAttribute(\"Family\", IsNullable = false)]",
                "class " + G + "NameXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Name>]",
                "  " + S + ".XmlTypeInfo<" + G + "Name> Name");
        }

        [TestMethod]
        public void RepeatingChoiceThatHoldsAWildcard_IsMappedAsMembersThatEachRepeat_AndIsReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:group name="Extras">
                    <xs:sequence>
                      <xs:element name="Note" type="xs:string"/>
                      <xs:any namespace="##other" processContents="lax"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:element name="Feed">
                    <xs:complexType>
                      <xs:choice maxOccurs="unbounded">
                        <xs:element name="Title" type="xs:string"/>
                        <xs:sequence>
                          <xs:element name="Link" type="xs:anyURI"/>
                          <xs:any namespace="##other" processContents="lax"/>
                        </xs:sequence>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Entry">
                    <xs:complexType>
                      <xs:choice maxOccurs="unbounded">
                        <xs:element name="Title" type="xs:string"/>
                        <xs:group ref="Extras"/>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "feed.xsd");

            diagnostics.Should().Equal(
                "Info XMLESS9200: The xs:choice in 'Feed' is generated as optional members. @ feed.xsd(9,7)-(9,16) xs:choice",
                "Warning XMLESS9100: The repeating xs:choice in 'Feed' is generated as one list per element, so their order is not kept. @ feed.xsd(9,17)-(9,26) maxOccurs",
                "Info XMLESS9200: The xs:choice in 'Entry' is generated as optional members. @ feed.xsd(20,7)-(20,16) xs:choice",
                "Warning XMLESS9100: The repeating xs:choice in 'Entry' is generated as one list per element, so their order is not kept. @ feed.xsd(20,17)-(20,26) maxOccurs");
            declared.Should().Equal(
                "class " + G + "Feed [" + S + ".XmlRootAttribute(\"Feed\")]",
                "  System.Collections.Generic.List<string> Title",
                "  System.Collections.Generic.List<System.Uri> Link",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "Entry [" + S + ".XmlRootAttribute(\"Entry\")]",
                "  System.Collections.Generic.List<string> Title",
                "  System.Collections.Generic.List<string> Note",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "FeedXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Feed>, " + S + ".XmlSerializableAttribute<" + G + "Entry>]",
                "  " + S + ".XmlTypeInfo<" + G + "Feed> Feed",
                "  " + S + ".XmlTypeInfo<" + G + "Entry> Entry");
        }

        [TestMethod]
        public void GroupReferenceInAComplexType_AddsTheMembersOfTheGroup()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:group name="Address">
                    <xs:sequence>
                      <xs:element name="Street" type="xs:string"/>
                      <xs:element name="City" type="xs:string"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:element name="Shop">
                    <xs:complexType>
                      <xs:group ref="Address"/>
                      <xs:attribute name="id" type="xs:int" use="required"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "shop.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Shop [" + S + ".XmlRootAttribute(\"Shop\")]",
                "  required int id [" + S + ".XmlAttributeAttribute(\"id\")]",
                "  required string Street [" + S + ".XmlElementAttribute(\"Street\", IsNullable = false)]",
                "  required string City [" + S + ".XmlElementAttribute(\"City\", IsNullable = false)]",
                "class " + G + "ShopXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Shop>]",
                "  " + S + ".XmlTypeInfo<" + G + "Shop> Shop");
        }

        [TestMethod]
        public void MixedTypeWithAnAttributeGroup_HasTheAttributesOfTheGroup()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:attributeGroup name="Styled">
                    <xs:attribute name="class" type="xs:string"/>
                    <xs:anyAttribute/>
                  </xs:attributeGroup>
                  <xs:element name="Para">
                    <xs:complexType mixed="true">
                      <xs:sequence minOccurs="0" maxOccurs="unbounded">
                        <xs:element name="b" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute name="lang" type="xs:language"/>
                      <xs:attributeGroup ref="Styled"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "para.xsd");

            // The wildcard of the group keeps the attributes no member names, as it does for a type that is not mixed.
            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Para [" + S + ".XmlRootAttribute(\"Para\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\")]",
                "  string? class [" + S + ".XmlAttributeAttribute(\"class\")]",
                "  System.Collections.Generic.List<" + S + ".XmlMixedContentItem> Content [" + S + ".XmlMixedAttribute]",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "ParaXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Para>, " + S + ".XmlSerializableAttribute<" + S + ".XmlMixedText>]",
                "  " + S + ".XmlTypeInfo<" + G + "Para> Para",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlMixedText> XmlMixedText");
        }

        [TestMethod]
        public void MixedTypeWithAnAttributeWildcard_KeepsTheAttributesNoMemberNames()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Para">
                    <xs:complexType mixed="true">
                      <xs:sequence minOccurs="0" maxOccurs="unbounded">
                        <xs:element name="b" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute name="lang" type="xs:string"/>
                      <xs:anyAttribute processContents="skip"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "para.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Para [" + S + ".XmlRootAttribute(\"Para\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\")]",
                "  System.Collections.Generic.List<" + S + ".XmlMixedContentItem> Content [" + S + ".XmlMixedAttribute]",
                "  " + S + ".XmlExtensionData? Extra [" + S + ".XmlExtensionDataAttribute]",
                "class " + G + "ParaXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Para>, " + S + ".XmlSerializableAttribute<" + S + ".XmlMixedText>]",
                "  " + S + ".XmlTypeInfo<" + G + "Para> Para",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlMixedText> XmlMixedText");
            XmlSerializerXsdMappingTests.Execute(schema, "para.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Para lang=\"en\" style=\"bold\">a<b>b</b>c</Para>";
                        var context = new ParaXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Para)!;
                        return read.lang + "," + read.Content!.Count + "," + XmlSerializer.Serialize(read, context.Para);
                    }
                }
                """).Should().Be("en,3,<Para lang=\"en\" style=\"bold\">a<b>b</b>c</Para>");
        }

        [TestMethod]
        public void SchemaVersionOneOneAssertion_IsIgnored_AndIsReported()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Range">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Min" type="xs:int"/>
                        <xs:element name="Max" type="xs:int"/>
                      </xs:sequence>
                      <xs:assert test="Min le Max"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "range.xsd");

            diagnostics.Should().Equal("Info XMLESS9200: The xs:assert in 'Range' is not acted on. @ range.xsd(7,7)-(7,16) xs:assert");
            declared.Should().Equal(
                "class " + G + "Range [" + S + ".XmlRootAttribute(\"Range\")]",
                "  required int Min",
                "  required int Max",
                "class " + G + "RangeXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Range>]",
                "  " + S + ".XmlTypeInfo<" + G + "Range> Range");
        }

        [TestMethod]
        public void SchemaVersionOneOneOpenContent_IsNotRead_AndIsReportedAsALoss()
        {
            // Open content lets elements the content model does not name appear in a valid document (XML Schema 1.1,
            // Part 1, 3.4.2). The generated class has no member that holds them, so a document read and written again
            // loses them.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:complexType>
                      <xs:openContent mode="interleave">
                        <xs:any namespace="##other" processContents="lax"/>
                      </xs:openContent>
                      <xs:sequence>
                        <xs:element name="Text" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "note.xsd");

            diagnostics.Should().Equal("Warning XMLESS9100: The xs:openContent in 'Note' is not read, so the elements it allows are not kept. @ note.xsd(3,7)-(3,21) xs:openContent");
            declared.Should().Equal(
                "class " + G + "Note [" + S + ".XmlRootAttribute(\"Note\")]",
                "  required string Text [" + S + ".XmlElementAttribute(\"Text\", IsNullable = false)]",
                "class " + G + "NoteXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Note>]",
                "  " + S + ".XmlTypeInfo<" + G + "Note> Note");
        }

        [TestMethod]
        public void ElementDirectlyInAComplexType_IsLeftOut_AndIsReportedAsInvalid()
        {
            // A complex type holds its elements in a compositor or a group (XML Schema Part 1, 3.4.2). One written
            // straight into the type breaks the schema, and the rest of the type is still generated.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Card">
                    <xs:complexType>
                      <xs:element name="Stray" type="xs:string"/>
                      <xs:attribute name="id" type="xs:int" use="required"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "card.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The xs:element in 'Card' is outside a compositor. Wrap it in an xs:sequence. @ card.xsd(3,7)-(3,17) xs:element");
            declared.Should().Equal(
                "class " + G + "Card [" + S + ".XmlRootAttribute(\"Card\")]",
                "  required int id [" + S + ".XmlAttributeAttribute(\"id\")]",
                "class " + G + "CardXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Card>]",
                "  " + S + ".XmlTypeInfo<" + G + "Card> Card");
        }

        [TestMethod]
        public void AttributeInsideACompositor_IsLeftOut_AndIsReportedAsInvalid()
        {
            // A compositor holds elements, wildcards, groups and other compositors (XML Schema Part 1, 3.8.2). An
            // attribute declared in one breaks the schema, and the elements around it are still generated.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Card">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Title" type="xs:string"/>
                        <xs:attribute name="id" type="xs:int"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "card.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The xs:attribute in 'Card' is not allowed there. Remove it. @ card.xsd(5,9)-(5,21) xs:attribute");
            declared.Should().Equal(
                "class " + G + "Card [" + S + ".XmlRootAttribute(\"Card\")]",
                "  required string Title [" + S + ".XmlElementAttribute(\"Title\", IsNullable = false)]",
                "class " + G + "CardXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Card>]",
                "  " + S + ".XmlTypeInfo<" + G + "Card> Card");
        }

        [TestMethod]
        public void AnnotationThatDocumentsNothing_GivesWayToTheDocumentationOfTheType_AndWritesNoneOfItsOwn()
        {
            // The documentation of a class is the first xs:documentation with words in the annotation of its element,
            // else in that of its anonymous type. An empty annotation, and one whose documentation is blank, say nothing.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:annotation>
                      <xs:documentation>   </xs:documentation>
                    </xs:annotation>
                    <xs:complexType>
                      <xs:annotation>
                        <xs:documentation>A short note.</xs:documentation>
                      </xs:annotation>
                      <xs:sequence>
                        <xs:element name="Text" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Bare">
                    <xs:annotation/>
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Text" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", [new TestAdditionalText("notes.xsd", schema)], null);

            diagnostics.Where(d => d.Id.StartsWith("XMLESS", System.StringComparison.Ordinal)).Should().BeEmpty();
            System.Collections.Generic.List<string> DocumentationOf(string hint) => [.. generated.Single(tree => System.IO.Path.GetFileName(tree.FilePath) == hint).ToString()
                .Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.TrimStart().StartsWith("///", System.StringComparison.Ordinal))];
            DocumentationOf("XmlEssentials.Generated.Note.g.cs").Should().Equal("    /// <summary>", "    /// A short note.", "    /// </summary>");
            DocumentationOf("XmlEssentials.Generated.Bare.g.cs").Should().BeEmpty();
        }

        [TestMethod]
        public void ChoiceThatMayBeAbsent_IsNullWhenAbsent_AndOneThatAlsoRepeats_IsAnEmptyList()
        {
            // A choice with minOccurs="0" may leave out all of its elements, so its member is null when the document
            // has none and is left out when null. One that also repeats holds no items then, and starts empty.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Pay">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:choice minOccurs="0">
                          <xs:element name="Card" type="xs:string"/>
                          <xs:element name="Cash" type="xs:int"/>
                        </xs:choice>
                        <xs:choice minOccurs="0" maxOccurs="unbounded">
                          <xs:element name="Note" type="xs:string"/>
                          <xs:element name="Code" type="xs:int"/>
                        </xs:choice>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "pay.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Pay [" + S + ".XmlRootAttribute(\"Pay\")]",
                "  object? Item [" + S + ".XmlElementAttribute<System.String>(\"Card\"), " + S + ".XmlElementAttribute<System.Int32>(\"Cash\"), " + S + ".XmlIgnoreAttribute(Condition = " + S + ".XmlIgnoreCondition.WhenWritingNull)]",
                "  System.Collections.Generic.List<object> Items [" + S + ".XmlElementAttribute<System.String>(\"Note\"), " + S + ".XmlElementAttribute<System.Int32>(\"Code\")]",
                "class " + G + "PayXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Pay>]",
                "  " + S + ".XmlTypeInfo<" + G + "Pay> Pay");
            XmlSerializerXsdMappingTests.Execute(schema, "pay.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        var context = new PayXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var empty = XmlSerializer.Deserialize("<Pay/>", context.Pay)!;
                        var full = XmlSerializer.Deserialize("<Pay><Cash>2</Cash><Note>a</Note><Code>3</Code></Pay>", context.Pay)!;
                        return (empty.Item is null) + "," + empty.Items.Count + "|" + full.Item + "," + string.Join(",", full.Items) + "|" + XmlSerializer.Serialize(full, context.Pay);
                    }
                }
                """).Should().Be("True,0|2,a,3|<Pay><Cash>2</Cash><Note>a</Note><Code>3</Code></Pay>");
        }

        [TestMethod]
        public void MixedTypeThatRestrictsAMixedType_IsADerivedClass_ThatHoldsItsContentInTheBaseClass()
        {
            // A restriction declares again what it keeps of its base and adds no member (XML Schema Part 1, 3.4.2).
            // The content of a mixed type is held by the member of the class it derives from.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Para" mixed="true">
                    <xs:sequence>
                      <xs:element name="b" type="xs:string" minOccurs="0" maxOccurs="unbounded"/>
                    </xs:sequence>
                    <xs:attribute name="lang" type="xs:string"/>
                  </xs:complexType>
                  <xs:complexType name="Plain" mixed="true">
                    <xs:complexContent>
                      <xs:restriction base="Para">
                        <xs:attribute name="lang" type="xs:string"/>
                      </xs:restriction>
                    </xs:complexContent>
                  </xs:complexType>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "para.xsd");

            diagnostics.Should().Equal("Info XMLESS9200: 'Plain' is generated as a class derived from 'Para', and what it restricts is not enforced. @ para.xsd(9,7)-(9,21) xs:restriction");
            declared.Should().Equal(
                "class " + G + "Para [" + S + ".XmlRootAttribute(\"Para\"), " + S + ".XmlPolymorphicAttribute(DiscriminatorPlacement = CloudNimble.Text.Xml.XmlDiscriminatorPlacement.XsiType), " + S + ".XmlDerivedTypeAttribute<" + G + "Plain>(\"Plain\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\")]",
                "  System.Collections.Generic.List<" + S + ".XmlMixedContentItem> Content [" + S + ".XmlMixedAttribute]",
                "class " + G + "Plain : Para [" + S + ".XmlRootAttribute(\"Plain\")]",
                "class " + G + "ParaXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Para>, " + S + ".XmlSerializableAttribute<" + G + "Plain>, " + S + ".XmlSerializableAttribute<" + S + ".XmlMixedText>]",
                "  " + S + ".XmlTypeInfo<" + G + "Para> Para",
                "  " + S + ".XmlTypeInfo<" + G + "Plain> Plain",
                "  " + S + ".XmlTypeInfo<" + S + ".XmlMixedText> XmlMixedText");
        }

        [TestMethod]
        public void NamedGroupsOfAChoiceAndOfAnAll_AreBoundAsTheyAreWritten_AndTheAnnotationOfAGroupIsNotContent()
        {
            // A named group holds an annotation and one of xs:all, xs:choice or xs:sequence (XML Schema Part 1, 3.7.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:group name="Payment">
                    <xs:annotation>
                      <xs:documentation>How the order is paid.</xs:documentation>
                    </xs:annotation>
                    <xs:choice>
                      <xs:element name="Card" type="xs:string"/>
                      <xs:element name="Cash" type="xs:int"/>
                    </xs:choice>
                  </xs:group>
                  <xs:group name="Address">
                    <xs:all>
                      <xs:element name="City" type="xs:string"/>
                      <xs:element name="Zip" type="xs:string" minOccurs="0"/>
                    </xs:all>
                  </xs:group>
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:group ref="Payment"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Ship">
                    <xs:complexType>
                      <xs:group ref="Address"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "groups.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Order [" + S + ".XmlRootAttribute(\"Order\")]",
                "  required object Item [" + S + ".XmlElementAttribute<System.String>(\"Card\"), " + S + ".XmlElementAttribute<System.Int32>(\"Cash\")]",
                "class " + G + "Ship [" + S + ".XmlRootAttribute(\"Ship\")]",
                "  required string City [" + S + ".XmlElementAttribute(\"City\", IsNullable = false)]",
                "  string? Zip [" + S + ".XmlElementAttribute(\"Zip\", IsNullable = false)]",
                "class " + G + "GroupsXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Order>, " + S + ".XmlSerializableAttribute<" + G + "Ship>]",
                "  " + S + ".XmlTypeInfo<" + G + "Order> Order",
                "  " + S + ".XmlTypeInfo<" + G + "Ship> Ship");
        }

        [TestMethod]
        public void ChoiceOfAnElementOfANamedTypeAndOneOfAnAnonymousTypeThatExtendsIt_IsOneMemberOfTheNamedType()
        {
            // The class of the anonymous type derives from the class of its base, which is then the nearest class
            // both alternatives derive from.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="Box">
                    <xs:complexType>
                      <xs:choice>
                        <xs:element name="Plain" type="Shape"/>
                        <xs:element name="Sized">
                          <xs:complexType>
                            <xs:complexContent>
                              <xs:extension base="Shape">
                                <xs:sequence>
                                  <xs:element name="Size" type="xs:int"/>
                                </xs:sequence>
                              </xs:extension>
                            </xs:complexContent>
                          </xs:complexType>
                        </xs:element>
                      </xs:choice>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "box.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"Shape\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "Box_Sized : Shape [" + S + ".XmlRootAttribute(\"Sized\")]",
                "  required int Size",
                "class " + G + "Box [" + S + ".XmlRootAttribute(\"Box\")]",
                "  required " + G + "Shape Item [" + S + ".XmlElementAttribute<" + G + "Shape>(\"Plain\"), " + S + ".XmlElementAttribute<" + G + "Box_Sized>(\"Sized\")]",
                "class " + G + "BoxXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Shape>, " + S + ".XmlSerializableAttribute<" + G + "Box_Sized>, " + S + ".XmlSerializableAttribute<" + G + "Box>]",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "Box_Sized> Box_Sized",
                "  " + S + ".XmlTypeInfo<" + G + "Box> Box");
            XmlSerializerXsdMappingTests.Execute(schema, "box.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Box><Sized><Name>n</Name><Size>2</Size></Sized></Box>";
                        var context = new BoxXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Box)!;
                        return read.Item.GetType().Name + "," + ((Box_Sized)read.Item).Size + "|" + XmlSerializer.Serialize(read, context.Box);
                    }
                }
                """).Should().Be("Box_Sized,2|<Box><Sized><Name>n</Name><Size>2</Size></Sized></Box>");
        }

        [TestMethod]
        public void SubstituteWithAnAnonymousTypeThatExtendsTheHeadType_IsHeldByAMemberOfTheHeadType()
        {
            // The type of a member of a substitution group must derive from the type of the head (XML Schema Part 1,
            // 3.3.6), whether it is named or not, so a member of the head's type can hold each of them.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:complexType name="Shape">
                    <xs:sequence>
                      <xs:element name="Name" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:element name="shape" type="Shape"/>
                  <xs:element name="blob" substitutionGroup="shape">
                    <xs:complexType>
                      <xs:complexContent>
                        <xs:extension base="Shape">
                          <xs:sequence>
                            <xs:element name="Size" type="xs:int"/>
                          </xs:sequence>
                        </xs:extension>
                      </xs:complexContent>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Canvas">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element ref="shape"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "canvas.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Shape [" + S + ".XmlRootAttribute(\"shape\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "class " + G + "blob : Shape [" + S + ".XmlRootAttribute(\"blob\")]",
                "  required int Size",
                "class " + G + "Canvas [" + S + ".XmlRootAttribute(\"Canvas\")]",
                "  required " + G + "Shape shape [" + S + ".XmlElementAttribute<" + G + "Shape>(\"shape\"), " + S + ".XmlElementAttribute<" + G + "blob>(\"blob\")]",
                "class " + G + "CanvasXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Shape>, " + S + ".XmlSerializableAttribute<" + G + "blob>, " + S + ".XmlSerializableAttribute<" + G + "Canvas>]",
                "  " + S + ".XmlTypeInfo<" + G + "Shape> Shape",
                "  " + S + ".XmlTypeInfo<" + G + "blob> blob",
                "  " + S + ".XmlTypeInfo<" + G + "Canvas> Canvas");
            XmlSerializerXsdMappingTests.Execute(schema, "canvas.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Canvas><blob><Name>n</Name><Size>3</Size></blob></Canvas>";
                        var context = new CanvasXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Canvas)!;
                        return read.shape.GetType().Name + "," + ((blob)read.shape).Size + "|" + XmlSerializer.Serialize(read, context.Canvas);
                    }
                }
                """).Should().Be("blob,3|<Canvas><blob><Name>n</Name><Size>3</Size></blob></Canvas>");
        }

        #endregion

    }

}
