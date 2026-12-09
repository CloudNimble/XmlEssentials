using System;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// What the XSD generator does with what XML Schema does not allow, with type names it cannot resolve, and
    /// with the members a declaration says a document must have.
    /// </summary>
    /// <remarks>
    /// Each construct XML Schema rejects is reported as XMLESS8101 and left out, so the rest of the schema is still
    /// generated. The rules are those of XML Schema Part 1 (structures) and Part 2 (datatypes).
    /// </remarks>
    [TestClass]
    public class XmlSerializerXsdValidationTests
    {

        #region Fields

        private const string S = XmlSerializerXsdGeneratorTests.S;

        private const string G = "XmlEssentials.Generated.";

        private const string Xsi = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";

        /// <summary>
        /// A schema whose Row has a required element, an optional element, a required attribute and an optional
        /// attribute, to read documents that leave each out.
        /// </summary>
        private const string RowSchema = """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
              <xs:element name="Row">
                <xs:complexType>
                  <xs:sequence>
                    <xs:element name="Name" type="xs:string"/>
                    <xs:element name="Note" type="xs:string" minOccurs="0"/>
                  </xs:sequence>
                  <xs:attribute name="id" type="xs:int" use="required"/>
                  <xs:attribute name="tag" type="xs:string"/>
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """;

        /// <summary>
        /// Reads a document with the generated context and with reflection, and shows what each made of it.
        /// </summary>
        private const string ReadBothWays = """
            using CloudNimble.Text.Xml;
            using XmlEssentials.Generated;

            public static class Use
            {
                private static string Read(System.Func<Row?> read)
                {
                    try
                    {
                        var row = read()!;
                        return "read " + row.id + "," + row.Name + "," + (row.Note ?? "null") + "," + (row.tag ?? "null");
                    }
                    catch (XmlException ex)
                    {
                        return ex.Message;
                    }
                }

                private static string Both(string document)
                {
                    var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
                    var context = new RowXmlContext(options);
                    var generated = Read(() => XmlSerializer.Deserialize(document, context.Row));
                    var reflected = Read(() => XmlSerializer.Deserialize<Row>(document, new XmlSerializerOptions { OmitXmlDeclaration = true }));
                    return generated == reflected ? generated : generated + " | reflection: " + reflected;
                }

                public static string Run()
                {
                    return string.Join("\n",
                        Both("<Row id=\"1\"><Name>a</Name></Row>"),
                        Both("<Row id=\"1\" tag=\"t\"><Name>a</Name><Note>n</Note></Row>"),
                        Both("<Row id=\"1\"></Row>"),
                        Both("<Row><Name>a</Name></Row>"),
                        Both("<Row id=\"1\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Name xsi:nil=\"true\"/></Row>"));
                }
            }
            """;

        #endregion

        #region Public Methods

        [TestMethod]
        public void RequiredChoiceListAndWrapper_ThatADocumentLeavesOut_AreRejected_AsReflectionRejectsThem()
        {
            // A choice, a repeating element and a wrapper with minOccurs 1 must each appear (XML Schema Part 1, 3.9.4).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Order">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:choice>
                          <xs:element name="Card" type="xs:string"/>
                          <xs:element name="Cash" type="xs:int"/>
                        </xs:choice>
                        <xs:element name="Line" type="xs:string" maxOccurs="unbounded"/>
                        <xs:element name="Tags">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Tag" type="xs:string" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            XmlSerializerXsdMappingTests.Execute(schema, "order.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private static string Read(System.Func<Order?> read)
                    {
                        try
                        {
                            var order = read()!;
                            return "read " + order.Item + "," + order.Line.Count + "," + order.Tags.Count;
                        }
                        catch (XmlException ex)
                        {
                            return ex.Message;
                        }
                    }

                    private static string Both(string document)
                    {
                        var context = new OrderXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var generated = Read(() => XmlSerializer.Deserialize(document, context.Order));
                        var reflected = Read(() => XmlSerializer.Deserialize<Order>(document, new XmlSerializerOptions { OmitXmlDeclaration = true }));
                        return generated == reflected ? generated : generated + " | reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            Both("<Order><Cash>5</Cash><Line>a</Line><Tags><Tag>t</Tag></Tags></Order>"),
                            Both("<Order><Line>a</Line><Tags><Tag>t</Tag></Tags></Order>"),
                            Both("<Order><Cash>5</Cash><Tags><Tag>t</Tag></Tags></Order>"),
                            Both("<Order><Cash>5</Cash><Line>a</Line></Order>"));
                    }
                }
                """).Should().Be(
                    "read 5,1,1\n" +
                    "The required member 'Item' is missing. Path: /Order | LineNumber: 1 | BytePositionInLine: 55.\n" +
                    "The required member 'Line' is missing. Path: /Order | LineNumber: 1 | BytePositionInLine: 55.\n" +
                    "The required member 'Tags' is missing. Path: /Order | LineNumber: 1 | BytePositionInLine: 44.");
        }

        [TestMethod]
        public void SimpleContentOfAReferenceType_IsNeverNull_AndIsEmptyUntilItIsRead()
        {
            // An element of simple content always has a value; an empty element has the empty value of its type
            // (XML Schema Part 1, 3.3.4). xsi:nil would make the element nil, not its value.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Note">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension base="xs:string">
                          <xs:attribute name="lang" type="xs:string"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Blob">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension base="xs:base64Binary">
                          <xs:attribute name="kind" type="xs:string"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                  <xs:element name="Link">
                    <xs:complexType>
                      <xs:simpleContent>
                        <xs:extension base="xs:anyURI">
                          <xs:attribute name="rel" type="xs:string"/>
                        </xs:extension>
                      </xs:simpleContent>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "values.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Note [" + S + ".XmlRootAttribute(\"Note\")]",
                "  string? lang [" + S + ".XmlAttributeAttribute(\"lang\")]",
                "  string Value [" + S + ".XmlTextAttribute]",
                "class " + G + "Blob [" + S + ".XmlRootAttribute(\"Blob\")]",
                "  string? kind [" + S + ".XmlAttributeAttribute(\"kind\")]",
                "  byte[] Value [" + S + ".XmlTextAttribute]",
                "class " + G + "Link [" + S + ".XmlRootAttribute(\"Link\")]",
                "  string? rel [" + S + ".XmlAttributeAttribute(\"rel\")]",
                "  System.Uri Value [" + S + ".XmlTextAttribute]",
                "class " + G + "ValuesXmlContext : XmlSerializerContext [" + string.Join(", ", new[] { "Note", "Blob", "Link" }.Select(name => S + ".XmlSerializableAttribute<" + G + name + ">")) + "]",
                "  " + S + ".XmlTypeInfo<" + G + "Note> Note",
                "  " + S + ".XmlTypeInfo<" + G + "Blob> Blob",
                "  " + S + ".XmlTypeInfo<" + G + "Link> Link");
            XmlSerializerXsdMappingTests.Execute(schema, "values.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private static string Both<T>(string document, CloudNimble.Text.Xml.Serialization.XmlTypeInfo<T> typeInfo)
                    {
                        var reflection = new XmlSerializerOptions { OmitXmlDeclaration = true };
                        var generated = XmlSerializer.Serialize(XmlSerializer.Deserialize(document, typeInfo)!, typeInfo);
                        var reflected = XmlSerializer.Serialize(XmlSerializer.Deserialize<T>(document, reflection)!, reflection);
                        return generated == reflected ? generated : generated + " | reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        var context = new ValuesXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var note = new Note();
                        var blob = new Blob();
                        var link = new Link();
                        return "[" + note.Value + "]," + blob.Value.Length + ",[" + link.Value.OriginalString + "]," + link.Value.IsAbsoluteUri + "\n"
                            + Both("<Note lang=\"en\"></Note>", context.Note) + "\n"
                            + Both("<Blob kind=\"k\"/>", context.Blob) + "\n"
                            + Both("<Link rel=\"self\"/>", context.Link);
                    }
                }
                """).Should().Be(
                    "[],0,[],False\n" +
                    "<Note lang=\"en\"></Note>\n" +
                    "<Blob kind=\"k\"></Blob>\n" +
                    "<Link rel=\"self\"></Link>");
        }

        [TestMethod]
        public void NillableElement_IsRequiredAndNullable_AndReadsNilAsNull()
        {
            // A nillable element that must appear may appear as nil, which has no value (XML Schema Part 1, 3.3.1 and
            // the validation rule for xsi:nil in 3.3.4), so the member is required and nullable: the document must
            // have the element, and may mark it nil.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Name" type="xs:string" nillable="true"/>
                        <xs:element name="Count" type="xs:int" nillable="1"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string? Name",
                "  required int? Count",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
            XmlSerializerXsdMappingTests.Execute(schema, "row.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        const string document = "<Row xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Name xsi:nil=\"true\" /><Count xsi:nil=\"true\" /></Row>";
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var read = XmlSerializer.Deserialize(document, context.Row)!;
                        string missing;
                        try
                        {
                            XmlSerializer.Deserialize("<Row><Name>a</Name></Row>", context.Row);
                            missing = "read";
                        }
                        catch (XmlException ex)
                        {
                            missing = ex.Message;
                        }

                        return (read.Name is null) + "," + (read.Count is null) + "," + XmlSerializer.Serialize(read, context.Row) + "\n" + missing;
                    }
                }
                """).Should().Be(
                    "True,True,<Row><Name xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Count xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Row>\n"
                    + "The required member 'Count' is missing. Path: /Row | LineNumber: 1 | BytePositionInLine: 26.");
        }

        [TestMethod]
        public void OptionalWrapperThatIsNotNillable_IsNullable_AndLeftOutWhenNull()
        {
            // A wrapper that may be absent is null when it is, and a null is left out, under every ignore condition:
            // only nillable="true" allows xsi:nil (XML Schema Part 1, 3.3.4), so the wrapper is never nil.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Tags" minOccurs="0">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Tag" type="xs:string" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  System.Collections.Generic.List<string>? Tags [" + S + ".XmlArrayAttribute(\"Tags\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Tag\")]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
            XmlSerializerXsdMappingTests.Execute(schema, "row.xsd", """
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultIgnoreCondition = XmlIgnoreCondition.Never });
                        return XmlSerializer.Serialize(new Row(), context.Row) + "," + (XmlSerializer.Deserialize("<Row/>", context.Row)!.Tags is null);
                    }
                }
                """).Should().Be("<Row/>,True");
        }

        [TestMethod]
        public void OptionalNillableWrapper_IsNullable_ReadsNilAndAbsenceAsNull_AndWritesNullAsNil()
        {
            // A wrapper that may be absent and is nillable may be left out or marked nil (XML Schema Part 1, 3.9.4 and
            // the validation rule for xsi:nil in 3.3.4). A wrapper with no items is an empty list.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Tags" minOccurs="0" nillable="true">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Tag" type="xs:string" minOccurs="0" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  System.Collections.Generic.List<string>? Tags [" + S + ".XmlArrayAttribute(\"Tags\"), " + S + ".XmlArrayItemAttribute(\"Tag\")]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
            XmlSerializerXsdMappingTests.Execute(schema, "row.xsd", """
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private static string Both(string document)
                    {
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var generated = XmlSerializer.Deserialize(document, context.Row)!.Tags;
                        var reflected = XmlSerializer.Deserialize<Row>(document, new XmlSerializerOptions { OmitXmlDeclaration = true })!.Tags;
                        var shown = generated is null ? "null" : "count " + generated.Count;
                        var other = reflected is null ? "null" : "count " + reflected.Count;
                        return shown == other ? shown : shown + " | reflection: " + other;
                    }

                    public static string Run()
                    {
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var leftOut = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull });
                        return string.Join("\n",
                            XmlSerializer.Serialize(new Row(), context.Row),
                            XmlSerializer.Serialize(new Row(), leftOut.Row),
                            Both("<Row/>"),
                            Both("<Row xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Tags xsi:nil=\"true\"/></Row>"),
                            Both("<Row><Tags/></Row>"));
                    }
                }
                """).Should().Be(
                    "<Row><Tags xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></Row>\n" +
                    "<Row/>\n" +
                    "null\n" +
                    "null\n" +
                    "count 0");
        }

        [TestMethod]
        public void RequiredWrapperThatIsNotNillable_RefusesNil_AsReflectionDoes()
        {
            // A wrapper that must be present and is not nillable may not be marked nil (XML Schema Part 1, the
            // validation rule for xsi:nil in 3.3.4): required says it is present, and IsNullable = false that it is
            // never nil. A wrapper with no items is an empty list.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Tags">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Tag" type="xs:string" minOccurs="0" maxOccurs="unbounded"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required System.Collections.Generic.List<string> Tags [" + S + ".XmlArrayAttribute(\"Tags\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Tag\")]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
            XmlSerializerXsdMappingTests.Execute(schema, "row.xsd", """
                using CloudNimble.Text.Xml;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private static string Read(System.Func<Row?> read)
                    {
                        try
                        {
                            return "count " + read()!.Tags.Count;
                        }
                        catch (XmlException ex)
                        {
                            return ex.Message;
                        }
                    }

                    private static string Both(string document)
                    {
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        var generated = Read(() => XmlSerializer.Deserialize(document, context.Row));
                        var reflected = Read(() => XmlSerializer.Deserialize<Row>(document, new XmlSerializerOptions { OmitXmlDeclaration = true }));
                        return generated == reflected ? generated : generated + " | reflection: " + reflected;
                    }

                    public static string Run()
                    {
                        return string.Join("\n",
                            Both("<Row xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Tags xsi:nil=\"true\"/></Row>"),
                            Both("<Row><Tags/></Row>"));
                    }
                }
                """).Should().Be(
                    "The member 'Tags' cannot be nil. Path: /Row/Tags | LineNumber: 1 | BytePositionInLine: 82.\n" +
                    "count 0");
        }

        [TestMethod]
        public void OptionalElementThatIsNotNillable_IsNullable_AndRefusesNil()
        {
            // An element that may be absent and is not nillable has a value whenever it is present: xsi:nil on it is
            // not valid (XML Schema Part 1, the validation rule for xsi:nil in 3.3.4). A null is left out.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Note" type="xs:string" minOccurs="0"/>
                        <xs:element name="Qty" type="xs:int" minOccurs="0"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  string? Note [" + S + ".XmlElementAttribute(\"Note\", IsNullable = false)]",
                "  int? Qty [" + S + ".XmlElementAttribute(\"Qty\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
            XmlSerializerXsdMappingTests.Execute(schema, "row.xsd", """
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                public static class Use
                {
                    public static string Run()
                    {
                        var context = new RowXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultIgnoreCondition = XmlIgnoreCondition.Never });
                        string nil;
                        try
                        {
                            XmlSerializer.Deserialize("<Row xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Note xsi:nil=\"true\"/></Row>", context.Row);
                            nil = "read";
                        }
                        catch (XmlException ex)
                        {
                            nil = ex.Message;
                        }

                        var absent = XmlSerializer.Deserialize("<Row/>", context.Row)!;
                        return XmlSerializer.Serialize(new Row(), context.Row) + "\n" + (absent.Note is null) + "," + (absent.Qty is null) + "\n" + nil;
                    }
                }
                """).Should().Be(
                    "<Row/>\nTrue,True\n"
                    + "The member 'Note' cannot be nil. Path: /Row/Note | LineNumber: 1 | BytePositionInLine: 82.");
        }

        [TestMethod]
        public void LocalElementAndAttributeWithBothANameAndARef_AreReported_AndNotGenerated()
        {
            // A local element or attribute has a name or a ref, never both (XML Schema Part 1, 3.3.3 and 3.2.3).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Shared" type="xs:string"/>
                  <xs:attribute name="code" type="xs:string"/>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Both" ref="Shared"/>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                      <xs:attribute name="also" ref="code"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:element 'Both' in 'Row' has both a name and a ref. Remove the ref. @ row.xsd(6,9)-(6,19) xs:element",
                "Warning XMLESS8101: The xs:attribute 'also' in 'Row' has both a name and a ref. Remove the ref. @ row.xsd(9,7)-(9,19) xs:attribute");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void ElementsOfAnotherNamespaceInSchemaContent_AreReported_AndNotGenerated()
        {
            // Elements of other namespaces belong in xs:appinfo and xs:documentation only (XML Schema Part 1,
            // 3.13.2). An element whose xs: prefix was left off is in no namespace here.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:v="urn:vendor">
                  <xs:annotation>
                    <xs:appinfo><v:hint>kept out of the model</v:hint></xs:appinfo>
                  </xs:annotation>
                  <v:extra/>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <element name="Lost" type="xs:string"/>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The element 'extra' in 'row.xsd' is in the namespace 'urn:vendor', outside an annotation. Move it into an xs:appinfo. @ row.xsd(4,3)-(4,10) v:extra",
                "Warning XMLESS8101: The element 'element' in 'Row' is in no namespace. Give it the XML Schema prefix. @ row.xsd(8,9)-(8,16) element");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void IncludedFile_IsReportedOnce_AndItsElementClassesAndEnumerationsAreShared()
        {
            // The included file is a schema file of the project too, so it is read on its own and through the
            // include. Each class and enumeration is written once, and both contexts list it.
            const string included = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Kind">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="short"/>
                      <xs:enumeration value="long"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element type="xs:string"/>
                  <xs:element name="Note">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Text" type="xs:integre"/>
                      </xs:sequence>
                      <xs:attribute name="kind" type="Kind"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            const string including = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:include schemaLocation="b.xsd"/>
                </xs:schema>
                """;

            Microsoft.CodeAnalysis.AdditionalText[] files = [new TestAdditionalText("a.xsd", including), new TestAdditionalText("b.xsd", included)];
            var (compilation, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            // What is in the included file is reported once, in that file.
            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Warning XMLESS8101: A global xs:element in 'b.xsd' has no name. Add a name attribute. @ b.xsd(7,3)-(7,13) xs:element",
                "Warning XMLESS8101: The type 'xs:integre' that 'Note' refers to is not a type of XML Schema. Name a built-in type. @ b.xsd(11,32)-(11,36) type");
            compilation.GetDiagnostics().Where(d => d.Severity is Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Select(d => d.ToString()).Should().BeEmpty();
            generated.Select(tree => System.IO.Path.GetFileName(tree.FilePath)).Where(name => !name.EndsWith("XmlContext.g.cs", System.StringComparison.Ordinal)).Should().Equal(
                "XmlEssentials.Generated.Kind.g.cs",
                "XmlEssentials.Generated.Note.g.cs");
            foreach (var context in new[] { "AXmlContext", "BXmlContext" })
            {
                compilation.GetTypeByMetadataName("XmlEssentials.Generated." + context)!.GetMembers()
                    .Where(member => member.Kind is Microsoft.CodeAnalysis.SymbolKind.Property && member.Name is "Kind" or "Note").Select(member => member.Name).Should().Equal("Kind", "Note");
            }
        }

        [TestMethod]
        public void DeclarationWithNoNameInARedefine_IsReported_AsAGlobalOne()
        {
            // What xs:redefine holds is a global definition, so it has a name (XML Schema Part 1, 4.2.2). The
            // redefine itself is not acted on.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:redefine schemaLocation="base.xsd">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="A" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:redefine>
                  <xs:element name="Row" type="xs:string"/>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: A global xs:complexType in 'row.xsd' has no name. Add a name attribute. @ row.xsd(2,5)-(2,19) xs:complexType",
                "Warning XMLESS9100: The xs:redefine in 'row.xsd' is not read, so the components it redefines are not generated. @ row.xsd(1,3)-(1,14) xs:redefine");
            declared.Should().BeEmpty();
        }

        [TestMethod]
        public void ElementOfAnotherNamespaceInARestriction_IsReported_AndTheRestrictionStands()
        {
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Code">
                    <xs:restriction base="xs:string">
                      <maxLength value="4"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="C" type="Code"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The element 'maxLength' in 'Code' is in no namespace. Give it the XML Schema prefix. @ row.xsd(3,7)-(3,16) maxLength");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string C [" + S + ".XmlElementAttribute(\"C\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void MaxOccursOfZeroWithTheDefaultMinimum_AndAMinimumWithNoDigits_AreReported()
        {
            // minOccurs defaults to 1, which is above maxOccurs 0 (XML Schema Part 1, 3.9.6). A sign with no digits
            // and an empty value are no lexical form of nonNegativeInteger.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Never" type="xs:string" maxOccurs="0"/>
                        <xs:element name="Sign" type="xs:string" minOccurs="+"/>
                        <xs:element name="Empty" type="xs:string" minOccurs=""/>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:element 'Never' in 'Row' has minOccurs '1' greater than maxOccurs '0'. Lower minOccurs to 0. @ row.xsd(4,9)-(4,19) xs:element",
                "Warning XMLESS8101: The xs:element 'Sign' in 'Row' has minOccurs '+', which is not a number. Set minOccurs to a non-negative integer. @ row.xsd(5,49)-(5,58) minOccurs",
                "Warning XMLESS8101: The xs:element 'Empty' in 'Row' has minOccurs '', which is not a number. Set minOccurs to a non-negative integer. @ row.xsd(6,50)-(6,59) minOccurs");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void EnumerationsOfOneNameInTwoFilesThatDoNotIncludeEachOther_AreReported()
        {
            // Two files that generate into one C# namespace each define Kind, with other values.
            const string first = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Kind">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="a"/>
                    </xs:restriction>
                  </xs:simpleType>
                </xs:schema>
                """;
            const string second = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Kind">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="b"/>
                    </xs:restriction>
                  </xs:simpleType>
                </xs:schema>
                """;

            Microsoft.CodeAnalysis.AdditionalText[] files = [new TestAdditionalText("a.xsd", first), new TestAdditionalText("b.xsd", second)];
            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS9000: The generated C# name 'Kind' is used more than once. Rename one of the schema components that produce it. @ b.xsd(1,17)-(1,21) name");
            generated.Select(tree => System.IO.Path.GetFileName(tree.FilePath)).Should().Equal("XmlEssentials.Generated.Kind.g.cs", "XmlEssentials.Generated.AXmlContext.g.cs");
        }

        [TestMethod]
        public void EnumerationWithTheNameOfTheClassOfAnAnonymousTypeInAnotherFile_IsReported_AndNotGenerated()
        {
            // The first file writes Row_Kind, the class of the anonymous type of Kind in Row. The second, in the same
            // C# namespace, defines an enumeration of that name. The class stays, and the enumeration is reported.
            const string first = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Kind">
                          <xs:complexType>
                            <xs:sequence>
                              <xs:element name="Id" type="xs:int"/>
                            </xs:sequence>
                          </xs:complexType>
                        </xs:element>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;
            const string second = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Row_Kind">
                    <xs:restriction base="xs:string">
                      <xs:enumeration value="a"/>
                    </xs:restriction>
                  </xs:simpleType>
                </xs:schema>
                """;

            Microsoft.CodeAnalysis.AdditionalText[] files = [new TestAdditionalText("a.xsd", first), new TestAdditionalText("b.xsd", second)];
            var (_, diagnostics, generated) = GeneratorTestHost.Run("public static class Marker { }", files, null);

            GeneratorTestHost.DescribeSchemaDiagnostics(diagnostics, files).Should().Equal(
                "Error XMLESS9000: The generated C# name 'Row_Kind' is used more than once. Rename one of the schema components that produce it. @ b.xsd(1,17)-(1,21) name");
            generated.Select(tree => System.IO.Path.GetFileName(tree.FilePath)).Order(System.StringComparer.Ordinal).Should().Equal(
                "XmlEssentials.Generated.AXmlContext.g.cs",
                "XmlEssentials.Generated.Row.g.cs",
                "XmlEssentials.Generated.Row_Kind.g.cs");
        }

        [TestMethod]
        public void GlobalDeclarationsWithNoName_AreReported_AndNotGenerated()
        {
            // Each declaration and definition at the top of a schema has a name (XML Schema Part 1, 3.2.2, 3.3.2,
            // 3.4.2, 3.6.2, 3.7.2 and Part 2, 4.1.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element type="xs:string"/>
                  <xs:attribute type="xs:string"/>
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="Lost" type="xs:string"/>
                    </xs:sequence>
                  </xs:complexType>
                  <xs:simpleType>
                    <xs:restriction base="xs:string"/>
                  </xs:simpleType>
                  <xs:group>
                    <xs:sequence>
                      <xs:element name="Gone" type="xs:string"/>
                    </xs:sequence>
                  </xs:group>
                  <xs:attributeGroup>
                    <xs:attribute name="gone" type="xs:string"/>
                  </xs:attributeGroup>
                  <xs:element name="Row" type="xs:string"/>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: A global xs:element in 'row.xsd' has no name. Add a name attribute. @ row.xsd(1,3)-(1,13) xs:element",
                "Warning XMLESS8101: A global xs:attribute in 'row.xsd' has no name. Add a name attribute. @ row.xsd(2,3)-(2,15) xs:attribute",
                "Warning XMLESS8101: A global xs:complexType in 'row.xsd' has no name. Add a name attribute. @ row.xsd(3,3)-(3,17) xs:complexType",
                "Warning XMLESS8101: A global xs:simpleType in 'row.xsd' has no name. Add a name attribute. @ row.xsd(8,3)-(8,16) xs:simpleType",
                "Warning XMLESS8101: A global xs:group in 'row.xsd' has no name. Add a name attribute. @ row.xsd(11,3)-(11,11) xs:group",
                "Warning XMLESS8101: A global xs:attributeGroup in 'row.xsd' has no name. Add a name attribute. @ row.xsd(16,3)-(16,20) xs:attributeGroup");
            declared.Should().BeEmpty();
        }

        [TestMethod]
        public void SimpleTypeRestrictionWithASimpleTypeOfItsOwn_HasTheTypeOfThatSimpleType()
        {
            // A restriction may give the type it restricts as a simple type of its own instead of a base
            // (XML Schema Part 2, 4.1.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Small">
                    <xs:restriction>
                      <xs:simpleType>
                        <xs:restriction base="xs:int"/>
                      </xs:simpleType>
                      <xs:maxInclusive value="9"/>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Count" type="Small"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required int Count",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void SimpleTypeRestrictionWithBothABaseAndASimpleType_IsReported_AndMappedAsAString()
        {
            // A restriction has a base or a simple type of its own, not both (XML Schema Part 2, 4.1.2).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="Small">
                    <xs:restriction base="xs:int">
                      <xs:simpleType>
                        <xs:restriction base="xs:int"/>
                      </xs:simpleType>
                    </xs:restriction>
                  </xs:simpleType>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Count" type="Small"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The restriction of the simple type 'Small' has both a base and a nested simple type. Remove the base. @ row.xsd(2,5)-(2,19) xs:restriction");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Count [" + S + ".XmlElementAttribute(\"Count\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void OccurrencesThatAreNotNumbers_OrWhoseMinimumIsAboveTheMaximum_AreReported_AndNotGenerated()
        {
            // minOccurs is a nonNegativeInteger, maxOccurs is one or 'unbounded', and the minimum is not above the
            // maximum (XML Schema Part 1, 3.9.2 and 3.9.6). Each default is 1.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="A" type="xs:string" minOccurs="one"/>
                        <xs:element name="B" type="xs:string" minOccurs="-1"/>
                        <xs:element name="C" type="xs:string" minOccurs="3" maxOccurs="2"/>
                        <xs:element name="D" type="xs:string" minOccurs="2"/>
                        <xs:element name="E" type="xs:string" maxOccurs="0" minOccurs="1"/>
                        <xs:element name="F" type="xs:string" minOccurs="5" maxOccurs="unbounded"/>
                        <xs:sequence minOccurs="1.5">
                          <xs:element name="G" type="xs:string"/>
                        </xs:sequence>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The xs:element 'A' in 'Row' has minOccurs 'one', which is not a number. Set minOccurs to a non-negative integer. @ row.xsd(4,46)-(4,55) minOccurs",
                "Warning XMLESS8101: The xs:element 'B' in 'Row' has minOccurs '-1', which is not a number. Set minOccurs to a non-negative integer. @ row.xsd(5,46)-(5,55) minOccurs",
                "Warning XMLESS8101: The xs:element 'C' in 'Row' has minOccurs '3' greater than maxOccurs '2'. Lower minOccurs to 2. @ row.xsd(6,9)-(6,19) xs:element",
                "Warning XMLESS8101: The xs:element 'D' in 'Row' has minOccurs '2' greater than maxOccurs '1'. Lower minOccurs to 1. @ row.xsd(7,9)-(7,19) xs:element",
                "Warning XMLESS8101: The xs:element 'E' in 'Row' has minOccurs '1' greater than maxOccurs '0'. Lower minOccurs to 0. @ row.xsd(8,9)-(8,19) xs:element",
                "Warning XMLESS8101: The xs:sequence in 'Row' has minOccurs '1.5', which is not a number. Set minOccurs to a non-negative integer. @ row.xsd(10,21)-(10,30) minOccurs");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required System.Collections.Generic.List<string> F",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void ParticleThatMayOccurNoTimesAtMost_IsLeftOut_AndIsNotReported()
        {
            // maxOccurs="0" is valid, and the particle can never appear in a document (XML Schema Part 1, 3.9.1).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Never" type="xs:string" minOccurs="0" maxOccurs="0"/>
                        <xs:sequence minOccurs="0" maxOccurs="00">
                          <xs:element name="Nor" type="xs:string"/>
                        </xs:sequence>
                        <xs:element name="Kept" type="xs:string"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Kept [" + S + ".XmlElementAttribute(\"Kept\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void OccurrencesInEachLexicalFormOfTheirType_AreReadAsTheirNumber()
        {
            // A nonNegativeInteger may have a sign, leading zeros and surrounding whitespace, and has no upper
            // bound (XML Schema Part 2, 3.3.20 and 4.3.6).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Plus" type="xs:string" minOccurs="+0"/>
                        <xs:element name="Minus" type="xs:string" minOccurs="-0"/>
                        <xs:element name="Spaced" type="xs:string" minOccurs=" 0 "/>
                        <xs:element name="One" type="xs:string" minOccurs="001" maxOccurs="+1"/>
                        <xs:element name="Two" type="xs:string" maxOccurs="0002"/>
                        <xs:element name="Huge" type="xs:string" maxOccurs="99999999999999999999999999999999999999"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  string? Plus [" + S + ".XmlElementAttribute(\"Plus\", IsNullable = false)]",
                "  string? Minus [" + S + ".XmlElementAttribute(\"Minus\", IsNullable = false)]",
                "  string? Spaced [" + S + ".XmlElementAttribute(\"Spaced\", IsNullable = false)]",
                "  required string One [" + S + ".XmlElementAttribute(\"One\", IsNullable = false)]",
                "  required System.Collections.Generic.List<string> Two",
                "  required System.Collections.Generic.List<string> Huge",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void TypesThatResolveToNothing_AreReported_AndMappedAsAString()
        {
            // xs:integre is no type of XML Schema, and Missing is no type of this schema (XML Schema Part 1, 3.15.3).
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:t="urn:t" targetNamespace="urn:t">
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Count" type="xs:integre"/>
                        <xs:element name="Other" type="t:Missing"/>
                      </xs:sequence>
                      <xs:attribute name="size" type="xs:Int"/>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal(
                "Warning XMLESS8101: The type 'xs:integre' that 'Row' refers to is not a type of XML Schema. Name a built-in type. @ row.xsd(4,33)-(4,37) type",
                "Warning XMLESS8101: The type 't:Missing' that 'Row' refers to is not in the schema. Define a type named 'Missing'. @ row.xsd(5,33)-(5,37) type",
                "Warning XMLESS8101: The type 'xs:Int' that 'Row' refers to is not a type of XML Schema. Name a built-in type. @ row.xsd(7,32)-(7,36) type");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\", Namespace = \"urn:t\")]",
                "  string? size [" + S + ".XmlAttributeAttribute(\"size\")]",
                "  required string Count [" + S + ".XmlElementAttribute(\"Count\", Namespace = \"\", IsNullable = false)]",
                "  required string Other [" + S + ".XmlElementAttribute(\"Other\", Namespace = \"\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void TypeNameWithAPrefixNothingDeclares_IsReported_AndMappedAsAString()
        {
            // A prefix is bound by a namespace declaration in scope, or the name is not namespace-well-formed
            // (Namespaces in XML 1.0, 5). xsd is not declared here, so xsd:int names neither xs:int nor the
            // schema's own int.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="int">
                    <xs:restriction base="xs:boolean"/>
                  </xs:simpleType>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Count" type="xsd:int"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().Equal("Warning XMLESS8101: The type 'xsd:int' that 'Row' refers to has an undeclared prefix. Declare xmlns:xsd. @ row.xsd(7,33)-(7,37) type");
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Count [" + S + ".XmlElementAttribute(\"Count\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void TypeOfTheSchemaNamedAsABuiltInType_IsNotTakenForTheBuiltInType()
        {
            // A type name is a qualified name, and its prefix says which namespace it is in (XML Schema Part 1,
            // 3.15.3). decimal with no prefix is the type of this schema; xs:decimal is the built-in type.
            const string schema = """
                <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
                  <xs:simpleType name="decimal">
                    <xs:restriction base="xs:string"/>
                  </xs:simpleType>
                  <xs:element name="Row">
                    <xs:complexType>
                      <xs:sequence>
                        <xs:element name="Own" type="decimal"/>
                        <xs:element name="BuiltIn" type="xs:decimal"/>
                      </xs:sequence>
                    </xs:complexType>
                  </xs:element>
                </xs:schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required string Own [" + S + ".XmlElementAttribute(\"Own\", IsNullable = false)]",
                "  required decimal BuiltIn",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void TypeNameWithNoPrefix_IsInTheDefaultNamespace()
        {
            // With XML Schema as the default namespace, decimal with no prefix is the built-in type, whatever the
            // schema defines in no namespace (Namespaces in XML 1.0, 6.2).
            const string schema = """
                <schema xmlns="http://www.w3.org/2001/XMLSchema">
                  <element name="Row">
                    <complexType>
                      <sequence>
                        <element name="Amount" type="decimal"/>
                        <element name="When" type="date" minOccurs="0"/>
                      </sequence>
                    </complexType>
                  </element>
                </schema>
                """;

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required decimal Amount",
                "  System.DateOnly? When [" + S + ".XmlElementAttribute(\"When\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void RowSchema_DeclaresWhatTheSchemaRequiresAsRequired_AndWhatItDoesNotAsNullable()
        {
            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(RowSchema, "row.xsd");

            diagnostics.Should().BeEmpty();
            declared.Should().Equal(
                "class " + G + "Row [" + S + ".XmlRootAttribute(\"Row\")]",
                "  required int id [" + S + ".XmlAttributeAttribute(\"id\")]",
                "  string? tag [" + S + ".XmlAttributeAttribute(\"tag\")]",
                "  required string Name [" + S + ".XmlElementAttribute(\"Name\", IsNullable = false)]",
                "  string? Note [" + S + ".XmlElementAttribute(\"Note\", IsNullable = false)]",
                "class " + G + "RowXmlContext : XmlSerializerContext [" + S + ".XmlSerializableAttribute<" + G + "Row>]",
                "  " + S + ".XmlTypeInfo<" + G + "Row> Row");
        }

        [TestMethod]
        public void RowSchema_ReadsWhatMayBeLeftOut_AndRejectsWhatMustNot_AsReflectionDoes()
        {
            XmlSerializerXsdMappingTests.Execute(RowSchema, "row.xsd", ReadBothWays).Should().Be(
                "read 1,a,null,null\n" +
                "read 1,a,n,t\n" +
                "The required member 'Name' is missing. Path: /Row | LineNumber: 1 | BytePositionInLine: 19.\n" +
                "The required member 'id' is missing. Path: /Row | LineNumber: 1 | BytePositionInLine: 26.\n" +
                "The member 'Name' cannot be nil. Path: /Row/Name | LineNumber: 1 | BytePositionInLine: 89.");
        }

        [TestMethod]
        public void EveryShapeOfAnElementAndOfAWrapper_IsReadAndWrittenAsTheSchemaSays_ThroughTheContextAndReflection()
        {
            // minOccurs says whether the element must be present, which makes the member required, and nillable whether
            // it may be nil, which IsNullable = false says it may not. Each row reads the element absent, empty, nil and
            // with a value, then writes the member holding null and holding a value, through the generated context and
            // through reflection, which must agree.
            static string Element(string name, string occurs, string nillable) =>
                "<xs:element name=\"" + name + "\"><xs:complexType><xs:sequence><xs:element name=\"Value\" type=\"xs:string\"" + occurs + nillable + "/></xs:sequence></xs:complexType></xs:element>";
            static string Wrapper(string name, string occurs, string nillable) =>
                "<xs:element name=\"" + name + "\"><xs:complexType><xs:sequence><xs:element name=\"Items\"" + occurs + nillable
                + "><xs:complexType><xs:sequence><xs:element name=\"Item\" type=\"xs:string\" minOccurs=\"0\" maxOccurs=\"unbounded\"/></xs:sequence></xs:complexType></xs:element></xs:sequence></xs:complexType></xs:element>";
            const string Optional = " minOccurs=\"0\"";
            const string Nillable = " nillable=\"true\"";
            var schema = "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\">"
                + Element("OptionalNillable", Optional, Nillable) + Element("RequiredNillable", "", Nillable) + Element("OptionalNeverNil", Optional, "") + Element("RequiredNeverNil", "", "")
                + Wrapper("WrappedOptionalNillable", Optional, Nillable) + Wrapper("WrappedRequiredNillable", "", Nillable) + Wrapper("WrappedOptionalNeverNil", Optional, "") + Wrapper("WrappedRequiredNeverNil", "", "")
                + "</xs:schema>";

            var (declared, diagnostics) = XmlSerializerXsdMappingTests.Generate(schema, "shapes.xsd");

            diagnostics.Should().BeEmpty();
            declared.Where(line => line.StartsWith("  ", StringComparison.Ordinal) && !line.Contains("XmlTypeInfo")).Should().Equal(
                "  string? Value",
                "  required string? Value",
                "  string? Value [" + S + ".XmlElementAttribute(\"Value\", IsNullable = false)]",
                "  required string Value [" + S + ".XmlElementAttribute(\"Value\", IsNullable = false)]",
                "  System.Collections.Generic.List<string>? Items [" + S + ".XmlArrayAttribute(\"Items\"), " + S + ".XmlArrayItemAttribute(\"Item\")]",
                "  required System.Collections.Generic.List<string>? Items [" + S + ".XmlArrayAttribute(\"Items\"), " + S + ".XmlArrayItemAttribute(\"Item\")]",
                "  System.Collections.Generic.List<string>? Items [" + S + ".XmlArrayAttribute(\"Items\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Item\")]",
                "  required System.Collections.Generic.List<string> Items [" + S + ".XmlArrayAttribute(\"Items\", IsNullable = false), " + S + ".XmlArrayItemAttribute(\"Item\")]");
            XmlSerializerXsdMappingTests.Execute(schema, "shapes.xsd", """
                using System;
                using System.Collections.Generic;
                using CloudNimble.Text.Xml;
                using CloudNimble.Text.Xml.Serialization;
                using XmlEssentials.Generated;

                public static class Use
                {
                    private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";

                    private static readonly XmlSerializerOptions Reflection = new() { OmitXmlDeclaration = true };

                    private static string Try(Func<string> work)
                    {
                        try
                        {
                            return work();
                        }
                        catch (XmlException ex)
                        {
                            return ex.Message;
                        }
                    }

                    private static string Both<T>(XmlTypeInfo<T> info, Func<XmlTypeInfo<T>?, string> work)
                    {
                        var generated = Try(() => work(info));
                        var reflected = Try(() => work(null));
                        return generated == reflected ? generated : generated + " | reflection: " + reflected;
                    }

                    private static string Row<T>(XmlTypeInfo<T> info, string member, string value, Func<T, string> show, T holdingNull, T holdingValue)
                    {
                        var root = typeof(T).Name;
                        string Read(string body) => Both(info, i => show(i is null ? XmlSerializer.Deserialize<T>("<" + root + ">" + body + "</" + root + ">", Reflection)! : XmlSerializer.Deserialize("<" + root + ">" + body + "</" + root + ">", i)!));
                        string Write(T item) => Both(info, i => i is null ? XmlSerializer.Serialize(item, Reflection) : XmlSerializer.Serialize(item, i));
                        return root + ": " + string.Join(" | ", Read(""), Read("<" + member + "/>"), Read("<" + member + Nil + "/>"), Read("<" + member + ">" + value + "</" + member + ">"), Write(holdingNull), Write(holdingValue));
                    }

                    private static string Text(string? value) => value is null ? "null" : "'" + value + "'";

                    private static string List(List<string>? items) => items is null ? "null" : "[" + string.Join(",", items) + "]";

                    public static string Run()
                    {
                        var context = new ShapesXmlContext(new XmlSerializerOptions { OmitXmlDeclaration = true });
                        return string.Join("\n",
                            Row(context.OptionalNillable, "Value", "a", r => Text(r.Value), new OptionalNillable(), new OptionalNillable { Value = "a" }),
                            Row(context.RequiredNillable, "Value", "a", r => Text(r.Value), new RequiredNillable { Value = null }, new RequiredNillable { Value = "a" }),
                            Row(context.OptionalNeverNil, "Value", "a", r => Text(r.Value), new OptionalNeverNil(), new OptionalNeverNil { Value = "a" }),
                            Row(context.RequiredNeverNil, "Value", "a", r => Text(r.Value), new RequiredNeverNil { Value = null! }, new RequiredNeverNil { Value = "a" }),
                            Row(context.WrappedOptionalNillable, "Items", "<Item>a</Item>", r => List(r.Items), new WrappedOptionalNillable(), new WrappedOptionalNillable { Items = ["a"] }),
                            Row(context.WrappedRequiredNillable, "Items", "<Item>a</Item>", r => List(r.Items), new WrappedRequiredNillable { Items = null }, new WrappedRequiredNillable { Items = ["a"] }),
                            Row(context.WrappedOptionalNeverNil, "Items", "<Item>a</Item>", r => List(r.Items), new WrappedOptionalNeverNil(), new WrappedOptionalNeverNil { Items = ["a"] }),
                            Row(context.WrappedRequiredNeverNil, "Items", "<Item>a</Item>", r => List(r.Items), new WrappedRequiredNeverNil { Items = null! }, new WrappedRequiredNeverNil { Items = ["a"] }));
                    }
                }
                """).Should().Be(
                "OptionalNillable: null | '' | null | 'a' | <OptionalNillable><Value" + Xsi + " xsi:nil=\"true\"/></OptionalNillable> | <OptionalNillable><Value>a</Value></OptionalNillable>\n" +
                "RequiredNillable: The required member 'Value' is missing. Path: /RequiredNillable | LineNumber: 1 | BytePositionInLine: 38. | '' | null | 'a' | <RequiredNillable><Value" + Xsi + " xsi:nil=\"true\"/></RequiredNillable> | <RequiredNillable><Value>a</Value></RequiredNillable>\n" +
                "OptionalNeverNil: null | '' | The member 'Value' cannot be nil. Path: /OptionalNeverNil/Value | LineNumber: 1 | BytePositionInLine: 96. | 'a' | <OptionalNeverNil/> | <OptionalNeverNil><Value>a</Value></OptionalNeverNil>\n" +
                "RequiredNeverNil: The required member 'Value' is missing. Path: /RequiredNeverNil | LineNumber: 1 | BytePositionInLine: 38. | '' | The member 'Value' cannot be nil. Path: /RequiredNeverNil/Value | LineNumber: 1 | BytePositionInLine: 96. | 'a' | The required property or field 'Value' on type 'XmlEssentials.Generated.RequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /RequiredNeverNil. | <RequiredNeverNil><Value>a</Value></RequiredNeverNil>\n" +
                "WrappedOptionalNillable: null | [] | null | [a] | <WrappedOptionalNillable><Items" + Xsi + " xsi:nil=\"true\"/></WrappedOptionalNillable> | <WrappedOptionalNillable><Items><Item>a</Item></Items></WrappedOptionalNillable>\n" +
                "WrappedRequiredNillable: The required member 'Items' is missing. Path: /WrappedRequiredNillable | LineNumber: 1 | BytePositionInLine: 52. | [] | null | [a] | <WrappedRequiredNillable><Items" + Xsi + " xsi:nil=\"true\"/></WrappedRequiredNillable> | <WrappedRequiredNillable><Items><Item>a</Item></Items></WrappedRequiredNillable>\n" +
                "WrappedOptionalNeverNil: null | [] | The member 'Items' cannot be nil. Path: /WrappedOptionalNeverNil/Items | LineNumber: 1 | BytePositionInLine: 103. | [a] | <WrappedOptionalNeverNil/> | <WrappedOptionalNeverNil><Items><Item>a</Item></Items></WrappedOptionalNeverNil>\n" +
                "WrappedRequiredNeverNil: The required member 'Items' is missing. Path: /WrappedRequiredNeverNil | LineNumber: 1 | BytePositionInLine: 52. | [] | The member 'Items' cannot be nil. Path: /WrappedRequiredNeverNil/Items | LineNumber: 1 | BytePositionInLine: 103. | [a] | The required property or field 'Items' on type 'XmlEssentials.Generated.WrappedRequiredNeverNil' doesn't allow getting null values, because its element cannot be nil. Path: /WrappedRequiredNeverNil. | <WrappedRequiredNeverNil><Items><Item>a</Item></Items></WrappedRequiredNeverNil>");
        }

        #endregion

    }

}
