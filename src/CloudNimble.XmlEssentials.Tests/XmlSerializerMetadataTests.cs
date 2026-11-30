using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.Converters;
using CloudNimble.XmlEssentials.Tests.POCOs;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Types described by metadata, as a source-generated context describes them, are read and written by the same
    /// engine and with the same result as types the serializer maps through reflection.
    /// </summary>
    [TestClass]
    public class XmlSerializerMetadataTests
    {

        #region Fields

        private const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>";

        #endregion

        #region Public Methods

        [TestMethod]
        public void AbstractType_WithNoDerivedTypes_IsRefusedAsTheReflectionResolverRefusesIt()
        {
            // Nothing could be created for it, and writing a value as it would drop the members of the value's own type.
            FluentActions.Invoking(() => XmlMetadataServices.CreateObjectInfo(new XmlSerializerOptions(), new XmlObjectInfoValues<LonelyShape>()))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be("The type 'CloudNimble.XmlEssentials.Tests.POCOs.LonelyShape' is not supported.");
            FluentActions.Invoking(() => XmlSerializer.Serialize<LonelyShape>(null!, new XmlSerializerOptions()))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be("The type 'CloudNimble.XmlEssentials.Tests.POCOs.LonelyShape' is not supported.");
        }

        [TestMethod]
        public void ArrayInfo_ReadsAndWritesAnArray()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            FluentActions.Invoking(() => XmlMetadataServices.CreateArrayInfo<int>(null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.CreateArrayPropertyInfo<ArrayHolder, int>(null!)).Should().ThrowExactly<ArgumentNullException>();

            var info = XmlMetadataServices.CreateArrayInfo<int>(options);
            XmlSerializer.Serialize(new[] { 1, 2 }, info).Should().Be("<ArrayOfInt><int>1</int><int>2</int></ArrayOfInt>");
            XmlSerializer.Deserialize("<ArrayOfInt><int>1</int><int>2</int></ArrayOfInt>", info).Should().Equal(1, 2);

            var holder = XmlMetadataServices.CreateObjectInfo(options, new XmlObjectInfoValues<ArrayHolder>
            {
                ObjectCreator = static () => new ArrayHolder(),
                PropertyMetadataInitializer = static _ =>
                [
                    XmlMetadataServices.CreateArrayPropertyInfo(
                        new XmlPropertyInfoValues<ArrayHolder, int[]>
                        {
                            PropertyName = nameof(ArrayHolder.Values),
                            Getter = static h => h.Values!,
                            Setter = static (ref ArrayHolder h, int[] v) => h.Values = v,
                        }),
                ],
            });
            XmlSerializer.Serialize(new ArrayHolder { Values = [3, 4] }, holder).Should().Be("<ArrayHolder><Values>3</Values><Values>4</Values></ArrayHolder>");
            XmlSerializer.Deserialize("<ArrayHolder><Values>3</Values><Values>4</Values></ArrayHolder>", holder)!.Values.Should().Equal(3, 4);

            var people = XmlMetadataServices.CreateArrayInfo<Person>(options);
            XmlSerializer.Serialize(new[] { new Person { Name = "Ada", Age = 1 } }, people)
                .Should().Be("<ArrayOfPerson><Person><Name>Ada</Name><Age>1</Age></Person></ArrayOfPerson>");
        }

        [TestMethod]
        public void ConstructorParameters_AreFilledAndChecked()
        {
            Both(o => XmlSerializer.Serialize(new MetadataLine(2, "s") { Price = 1.5m }, o))
                .Should().Be("<MetadataLine><Qty>2</Qty><Sku>s</Sku><Price>1.5</Price></MetadataLine>");
            Both(o => XmlSerializer.Deserialize<MetadataLine>("<MetadataLine><Price>1.5</Price><Sku>s</Sku><Qty>2</Qty></MetadataLine>", o)!.ToString())
                .Should().Be("MetadataLine { Qty = 2, Sku = s, Price = 1.5 }");
            Both(o => XmlSerializer.Deserialize<MetadataLine>("<MetadataLine><Sku>s</Sku></MetadataLine>", o)!.ToString())
                .Should().Be("XmlException: The required constructor parameter 'Qty' is missing. Path: /MetadataLine | LineNumber: 1 | BytePositionInLine: 42.");
            Both(o => XmlSerializer.Deserialize<MetadataLine>("<MetadataLine><Qty>2</Qty><Sku" + Nil + "</MetadataLine>", o)!.ToString(), o => o.RespectNullableAnnotations = true)
                .Should().Be("XmlException: The constructor parameter 'Sku' on type 'CloudNimble.XmlEssentials.Tests.POCOs.MetadataLine' doesn't allow null values. Consider updating its nullability annotation. Path: /MetadataLine/Sku | LineNumber: 1 | BytePositionInLine: 102.");
        }

        [TestMethod]
        public void DerivedTypes_AreReadAndWritten()
        {
            Both(o => XmlSerializer.Serialize<FallbackProduct>(new FallbackBook { Title = "t", Author = "a" }, o))
                .Should().Be("<FallbackProduct kind=\"book\"><Title>t</Title><Author>a</Author></FallbackProduct>");
            Both(o => XmlSerializer.Deserialize<FallbackProduct>("<FallbackProduct kind=\"book\"><Title>t</Title><Author>a</Author></FallbackProduct>", o)!.GetType().Name)
                .Should().Be("FallbackBook");
        }

        [TestMethod]
        public void EnumAndNullableInfo_ReadAndWriteAnEnumeration()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            FluentActions.Invoking(() => XmlMetadataServices.CreateEnumInfo<ParcelStatus>(null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.CreateNullableInfo<ParcelStatus>(null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.CreateValuePropertyInfo<PopulatePoint, int>(null!)).Should().ThrowExactly<ArgumentNullException>();

            var info = XmlMetadataServices.CreateEnumInfo<ParcelStatus>(options);
            XmlSerializer.Serialize(ParcelStatus.Created, info).Should().Be("<ParcelStatus>Created</ParcelStatus>");
            XmlSerializer.Deserialize("<ParcelStatus>Created</ParcelStatus>", info).Should().Be(ParcelStatus.Created);

            var nullable = XmlMetadataServices.CreateNullableInfo<ParcelStatus>(options);
            XmlSerializer.Serialize((ParcelStatus?)null, nullable)
                .Should().Be("<ParcelStatus xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>");
            XmlSerializer.Deserialize("<ParcelStatus>Created</ParcelStatus>", nullable).Should().Be(ParcelStatus.Created);

            var custom = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            custom.Converters.Add(new NegatingIntConverter());
            XmlSerializer.Serialize((int?)5, XmlMetadataServices.CreateNullableInfo<int>(custom)).Should().Be("<int>-5</int>");

            var nullableCustom = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            nullableCustom.Converters.Add(new NegatingNullableIntConverter());
            XmlSerializer.Serialize((int?)5, XmlMetadataServices.CreateNullableInfo<int>(nullableCustom)).Should().Be("<int>-5</int>");

            var marked = XmlMetadataServices.CreateValuePropertyInfo(
                new XmlPropertyInfoValues<PopulatePoint, int>
                {
                    PropertyName = nameof(PopulatePoint.X),
                    Getter = static p => p.X,
                    Setter = static (ref PopulatePoint p, int v) => p.X = v,
                });
            marked.CreateHeldBox.Should().NotBeNull();
            marked.CreateHeldBox!().Should().BeOfType<XmlStructHeldBox<int>>();
        }

        [TestMethod]
        public void ExtensionData_IsKept()
        {
            const string xml = "<ExtraBag other=\"1\"><Name>n</Name><More>m</More></ExtraBag>";
            Both(o => XmlSerializer.Serialize(XmlSerializer.Deserialize<ExtraBag>(xml, o)!, o)).Should().Be(xml);
        }

        [TestMethod]
        public void GeneratedWriteHelpers_WriteContentAttributesCDataAndLeafTags()
        {
            var converter = (XmlConverter<int>)XmlSerializerOptions.Default.GetConverter(typeof(int));
            var info = XmlMetadataServices.CreateValueInfo(new XmlSerializerOptions { OmitXmlDeclaration = true }, converter);
            var buffer = new ArrayBufferWriter<byte>();
            var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { OmitXmlDeclaration = true });
            writer.WriteStartElement("n");
            XmlMetadataServices.Write(writer, 9, info);
            writer.WriteEndElement();
            writer.Dispose();
            Encoding.UTF8.GetString(buffer.WrittenSpan).Should().Be("<n>9</n>");

            var attrBuffer = new ArrayBufferWriter<byte>();
            var attrWriter = new Utf8XmlWriter(attrBuffer, new XmlWriterOptions { OmitXmlDeclaration = true });
            attrWriter.WriteStartElement("e");
            XmlMetadataServices.WriteAttribute(attrWriter, new XmlName("n"), 3, info);
            attrWriter.WriteEndElement();
            attrWriter.Dispose();
            Encoding.UTF8.GetString(attrBuffer.WrittenSpan).Should().Be("<e n=\"3\"/>");

            var cdata = new ArrayBufferWriter<byte>();
            var cdataWriter = new Utf8XmlWriter(cdata, new XmlWriterOptions { OmitXmlDeclaration = true });
            cdataWriter.WriteStartElement("n");
            XmlMetadataServices.WriteCData(cdataWriter, "a]]>b");
            cdataWriter.WriteEndElement();
            cdataWriter.Dispose();
            Encoding.UTF8.GetString(cdata.WrittenSpan).Should().Be("<n><![CDATA[a]]]]><![CDATA[>b]]></n>");

            // A value is written as CDATA in the text its converter writes.
            var typed = new ArrayBufferWriter<byte>();
            var typedWriter = new Utf8XmlWriter(typed, new XmlWriterOptions { OmitXmlDeclaration = true });
            typedWriter.WriteStartElement("n");
            XmlMetadataServices.WriteCData(typedWriter, -9, info);
            typedWriter.WriteEndElement();
            typedWriter.Dispose();
            Encoding.UTF8.GetString(typed.WrittenSpan).Should().Be("<n><![CDATA[-9]]></n>");

            var leaf = new ArrayBufferWriter<byte>();
            var leafWriter = new Utf8XmlWriter(leaf, new XmlWriterOptions { OmitXmlDeclaration = true });
            leafWriter.WriteStartElement("root");
            XmlMetadataServices.WriteLeafStart(leafWriter, "<n>"u8);
            leafWriter.WriteStringValue("x");
            XmlMetadataServices.WriteLeafEnd(leafWriter, "</n>"u8);
            leafWriter.WriteEndElement();
            leafWriter.Dispose();
            Encoding.UTF8.GetString(leaf.WrittenSpan).Should().Be("<root><n>x</n></root>");

            var live = new Utf8XmlWriter(new ArrayBufferWriter<byte>(), new XmlWriterOptions { OmitXmlDeclaration = true });
            live.WriteStartElement("e");
            FluentActions.Invoking(() => XmlMetadataServices.Write(null!, 1, info)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.Write(live, 1, null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteAttribute(null!, new XmlName("n"), 1, info)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteAttribute(live, new XmlName("n"), 1, null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteCData(null!, "x")).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteCData(null!, 1, info)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteCData(live, 1, null!)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteLeafStart(null!, "<n>"u8)).Should().ThrowExactly<ArgumentNullException>();
            FluentActions.Invoking(() => XmlMetadataServices.WriteLeafEnd(null!, "</n>"u8)).Should().ThrowExactly<ArgumentNullException>();
            live.WriteEndElement();
            live.Dispose();
        }

        [TestMethod]
        public void MemberConverters_ReadAndWriteTheirMembers()
        {
            var value = new MemberConverted { Flags = 255, Plain = 255, Hex = 255, Maybe = 16, Joined = [1, 2, 3] };
            const string xml = "<MemberConverted Flags=\"ff\"><Plain>255</Plain><Hex>ff</Hex><Maybe>10</Maybe><Joined>1,2,3</Joined></MemberConverted>";
            Both(o => XmlSerializer.Serialize(value, o)).Should().Be(xml);
            Both(o =>
            {
                var read = XmlSerializer.Deserialize<MemberConverted>(xml, o)!;
                return read.Flags + "," + read.Plain + "," + read.Hex + "," + read.Maybe + "," + string.Join(";", read.Joined!);
            }).Should().Be("255,255,255,16,1;2;3");
            Both(o => XmlSerializer.Deserialize<MemberConverted>("<MemberConverted><Maybe" + Nil + "</MemberConverted>", o)!.Maybe?.ToString() ?? "null").Should().Be("null");
        }

        [TestMethod]
        public void Members_OfEveryKind_AreMappedAsReflectionMapsThem()
        {
            var order = new MetadataOrder { Id = 7, Name = "n", Counts = { ["a"] = 1 }, Numbers = [1, 2], Origin = new PopulatePoint { X = 3, Y = 4 }, Revision = 9 };
            order.Lines.Add(new MetadataLine(2, "s"));
            const string xml =
                "<MetadataOrder Id=\"7\"><Counts><a>1</a></Counts><Lines><MetadataLine><Qty>2</Qty><Sku>s</Sku><Price>0</Price></MetadataLine></Lines>" +
                "<Name>n</Name><N>1</N><N>2</N><Origin><X>3</X><Y>4</Y></Origin></MetadataOrder>";
            Both(o => XmlSerializer.Serialize(order, o)).Should().Be(xml);
            Both(o => Show(XmlSerializer.Deserialize<MetadataOrder>(xml, o)!)).Should().Be("7|n|a=1|0 lines|1,2|3,4|0|null");
            Both(o => Show(XmlSerializer.Deserialize<MetadataOrder>(xml, o)!), o => o.PreferredObjectCreationHandling = XmlObjectCreationHandling.Populate)
                .Should().Be("7|n|a=1|1 lines|1,2|3,4|0|null");
        }

        [TestMethod]
        public void Options_AreAppliedWhenTheMetadataIsBound()
        {
            var order = new MetadataOrder { Id = 7, Revision = 9 };
            Both(o => XmlSerializer.Serialize(order, o), o => o.PropertyNamingPolicy = XmlNamingPolicy.CamelCase)
                .Should().Be("<metadataOrder id=\"7\"><counts/><lines/><name" + Nil + "<origin><x>0</x><y>0</y></origin></metadataOrder>");
            Both(o => XmlSerializer.Serialize(order, o), o => { o.IncludeFields = true; o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull; })
                .Should().Be("<MetadataOrder Id=\"7\"><Counts/><Lines/><Origin><X>0</X><Y>0</Y></Origin><Revision>9</Revision></MetadataOrder>");
            Both(o => XmlSerializer.Serialize(order, o), o => { o.IgnoreReadOnlyProperties = true; o.DefaultPropertyMapping = XmlPropertyMapping.Attribute; o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingDefault; })
                .Should().Be("<MetadataOrder Id=\"7\"><Counts/><Lines/></MetadataOrder>", "a value type that holds its default value is left out, and a collection with no setter is not");
            Both(o => XmlSerializer.Deserialize<Person>("<Person><name>n</name><AGE>3</AGE></Person>", o)!.Name + XmlSerializer.Deserialize<Person>("<Person><name>n</name><AGE>3</AGE></Person>", o)!.Age,
                o => o.PropertyNameCaseInsensitive = true).Should().Be("n3");
            Both(o => XmlSerializer.Deserialize<Person>("<Person><Other>1</Other></Person>", o)!.Age.ToString(), o => o.UnmappedMemberHandling = XmlUnmappedMemberHandling.Disallow)
                .Should().Be("XmlException: Unknown element 'Other'. Path: /Person | LineNumber: 1 | BytePositionInLine: 16.");
        }

        [TestMethod]
        public void Populate_SetsMembersOnTheObjectsThatExist()
        {
            const string xml = "<PopulateNested><Inner><Child><B>2</B></Child><List><int>9</int></List><Size>4</Size></Inner></PopulateNested>";
            Func<XmlSerializerOptions, string> read = o =>
            {
                var nested = XmlSerializer.Deserialize<PopulateNested>(xml, o)!;
                return nested.Inner.Size + "," + nested.Inner.Child.A + "," + nested.Inner.Child.B + "," + string.Join(";", nested.Inner.List);
            };
            Both(read).Should().Be("3,7,0,1");
            Both(read, o => o.PreferredObjectCreationHandling = XmlObjectCreationHandling.Populate).Should().Be("4,7,2,1;9");
        }

        [TestMethod]
        public void References_ArePreserved()
        {
            var node = new Node { Name = "root" };
            node.Child = node;
            const string xml = "<Node xmlns:ns1=\"urn:CloudNimble.Text.Xml:refs\" ns1:id=\"1\"><Child ns1:ref=\"1\"/><Name>root</Name></Node>";
            Both(o => XmlSerializer.Serialize(node, o), o => o.ReferenceHandler = XmlReferenceHandler.Preserve).Should().Be(xml);
            Both(o =>
            {
                var read = XmlSerializer.Deserialize<Node>(xml, o)!;
                return read.Name + "," + ReferenceEquals(read, read.Child);
            }, o => o.ReferenceHandler = XmlReferenceHandler.Preserve).Should().Be("root,True");
        }

        [TestMethod]
        public void BuiltInInfo_IsAReadyMadeOrSuppliedConverter_AndNeedsNoResolver()
        {
            // Generated code asks for the type info of a built-in value this way. The options have no resolver,
            // and none is needed: nothing is looked up by reflection.
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            XmlSerializer.Serialize(5, XmlMetadataServices.CreateBuiltInInfo<int>(options)).Should().Be("<int>5</int>");
            XmlSerializer.Serialize((int?)null, XmlMetadataServices.CreateBuiltInInfo<int?>(options))
                .Should().Be("<int xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/>");
            options.TypeInfoResolver.Should().BeNull();
            FluentActions.Invoking(() => XmlMetadataServices.CreateBuiltInInfo<Person>(options))
                .Should().ThrowExactly<NotSupportedException>().Which.Message.Should().Be($"The type '{typeof(Person)}' is not supported.");
            XmlMetadataServices.GetBuiltInTypeInfo(typeof(Person), options).Should().BeNull();

            // A converter the caller supplied comes first, and one that cannot convert the type is reported.
            var negating = new XmlSerializerOptions { OmitXmlDeclaration = true };
            negating.Converters.Add(new NegatingIntConverter());
            XmlSerializer.Serialize(5, XmlMetadataServices.CreateBuiltInInfo<int>(negating)).Should().Be("<int>-5</int>");
            XmlMetadataServices.GetBuiltInTypeInfo(typeof(int?), negating).Should().BeNull("the wrapper of a replaced converter is closed by generated code, not at run time");
            var wrongType = new XmlSerializerOptions();
            wrongType.Converters.Add(new UIntClaimingConverter());
            FluentActions.Invoking(() => XmlMetadataServices.GetBuiltInTypeInfo(typeof(uint), wrongType)).Should().ThrowExactly<InvalidOperationException>().Which.Message
                .Should().Be($"The converter '{typeof(UIntClaimingConverter).FullName}' is not compatible with the type 'System.UInt32'.");
        }

        [TestMethod]
        public void XmlSerializableAttribute_ExposesTheTypeArgument()
        {
            var attribute = new XmlSerializableAttribute<int> { TypeInfoPropertyName = "N", GenerationMode = XmlSourceGenerationMode.Metadata };
            attribute.Type.Should().Be(typeof(int));
            attribute.TypeInfoPropertyName.Should().Be("N");
            attribute.GenerationMode.Should().Be(XmlSourceGenerationMode.Metadata);
        }

        [TestMethod]
        public void XmlSourceGenerationOptionsAttribute_StartsWithEveryPropertyAtTheDefaultItDocuments()
        {
            // Every property the attribute declares, so one added later is held to its documented default too.
            var attribute = new XmlSourceGenerationOptionsAttribute();

            typeof(XmlSourceGenerationOptionsAttribute).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .Select(property => property.Name + "=" + (property.GetValue(attribute)?.ToString() ?? "null"))
                .Should().Equal(
                    "AttributeNamingPolicy=Unspecified",
                    "CharHandling=Character",
                    "DefaultCollectionMapping=Unwrapped",
                    "DefaultIgnoreCondition=Never",
                    "DefaultNamespace=null",
                    "DefaultPropertyMapping=Element",
                    "ElementNamingPolicy=Unspecified",
                    "EmitByteOrderMark=False",
                    "EnumHandling=Name",
                    "GenerationMode=Default",
                    "IgnoreReadOnlyFields=False",
                    "IgnoreReadOnlyProperties=False",
                    "IncludeFields=False",
                    "MaxDepth=0",
                    "MemberOrder=PropertiesFirst",
                    "OmitXmlDeclaration=False",
                    "PreferredObjectCreationHandling=Replace",
                    "PropertyNameCaseInsensitive=False",
                    "PropertyNamingPolicy=Unspecified",
                    "RespectNullableAnnotations=False",
                    "UnknownTypeHandling=XmlElement",
                    "UtcOffsetHandling=WriteOffset",
                    "WriteIndented=False",
                    "XmlVersion=Version10");
        }

        [TestMethod]
        public void SerializeHandler_WritesTheMembers_AndATypeWithNoMetadataCannotBeRead()
        {
            const string none = "The type info for 'CloudNimble.XmlEssentials.Tests.POCOs.Person' was generated in XmlSourceGenerationMode.Serialization, which provides no property metadata. " +
                "It can only write a type that has a write fast path, with the options it was compiled for. Use XmlSourceGenerationMode.Default or XmlSourceGenerationMode.Metadata.";
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            Action<Utf8XmlWriter, Person, XmlSerializerOptions> handler = static (writer, person, _) =>
            {
                writer.WriteStartElement("Fast");
                writer.WriteStringValue(person.Name);
                writer.WriteEndElement();
            };

            // With metadata and a handler, the handler writes and the metadata reads.
            var both = XmlMetadataServices.CreateObjectInfo(options, new XmlObjectInfoValues<Person>
            {
                ObjectCreator = static () => new Person(),
                PropertyMetadataInitializer = static _ => [new XmlPropertyInfoValues<Person, string?> { PropertyName = "Name", Getter = static p => p.Name, Setter = static (ref Person p, string? v) => p.Name = v }],
                SerializeHandler = handler,
            });
            XmlSerializer.Serialize(new Person { Name = "n" }, both).Should().Be("<Person><Fast>n</Fast></Person>");
            XmlSerializer.Deserialize("<Person><Name>n</Name></Person>", both)!.Name.Should().Be("n");

            // With a handler and no metadata, the type is written and cannot be read.
            var writeOnly = XmlMetadataServices.CreateObjectInfo(new XmlSerializerOptions { OmitXmlDeclaration = true }, new XmlObjectInfoValues<Person> { SerializeHandler = handler });
            XmlSerializer.Serialize(new Person { Name = "n" }, writeOnly).Should().Be("<Person><Fast>n</Fast></Person>");
            FluentActions.Invoking(() => XmlSerializer.Deserialize("<Person><Name>n</Name></Person>", writeOnly))
                .Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be(none);

            // With neither, which is what a serialization-only context gives for options it was not compiled for, nothing works.
            var neither = XmlMetadataServices.CreateObjectInfo(new XmlSerializerOptions { OmitXmlDeclaration = true }, new XmlObjectInfoValues<Person>());
            FluentActions.Invoking(() => XmlSerializer.Serialize(new Person { Name = "n" }, neither))
                .Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be(none);
            FluentActions.Invoking(() => XmlSerializer.Deserialize("<Person><Name>n</Name></Person>", neither))
                .Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be(none);
        }

        [TestMethod]
        public void CanUseSerializeHandler_IsTrueOnlyForTheOptionsTheFastPathWasCompiledFor()
        {
            static bool Can(Action<XmlSerializerOptions>? configure = null)
            {
                var options = new XmlSerializerOptions();
                configure?.Invoke(options);
                return XmlMetadataServices.CanUseSerializeHandler(options, null, null, XmlPropertyMapping.Element, XmlCollectionMapping.Unwrapped, false, typeof(Person), typeof(int));
            }

            Can().Should().BeTrue();
            Can(o => o.PropertyNamingPolicy = XmlNamingPolicy.CamelCase).Should().BeFalse();
            Can(o => o.ElementNamingPolicy = XmlNamingPolicy.CamelCase).Should().BeFalse();
            Can(o => o.AttributeNamingPolicy = XmlNamingPolicy.CamelCase).Should().BeFalse();
            Can(o => o.DefaultPropertyMapping = XmlPropertyMapping.Attribute).Should().BeFalse();
            Can(o => o.IncludeFields = true).Should().BeFalse();
            Can(o => o.IgnoreReadOnlyProperties = true).Should().BeFalse();
            Can(o => o.IgnoreReadOnlyFields = true).Should().BeFalse();
            Can(o => o.DefaultCollectionMapping = XmlCollectionMapping.Wrapped).Should().BeFalse();
            Can(o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNullReference).Should().BeFalse("the fast path does not tell a nullable value from a reference");
            Can(o => o.DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull).Should().BeTrue();
            Can(o => o.CharHandling = XmlCharHandling.Number).Should().BeFalse();
            Can(o => o.UtcOffsetHandling = XmlUtcOffsetHandling.WriteZ).Should().BeFalse();
            Can(o => o.MemberOrder = XmlMemberOrder.FieldsFirst).Should().BeFalse();
            Can(o => o.ReferenceHandler = XmlReferenceHandler.Preserve).Should().BeFalse();
            Can(o => o.Converters.Add(new HexInt32Converter())).Should().BeFalse("the fast path writes an int directly");
            Can(o => o.WriteIndented = true).Should().BeTrue("the writer indents whatever writes to it");

            var camel = new XmlSerializerOptions { PropertyNamingPolicy = XmlNamingPolicy.CamelCase };
            XmlMetadataServices.CanUseSerializeHandler(camel, XmlNamingPolicy.CamelCase, XmlNamingPolicy.CamelCase, XmlPropertyMapping.Element, XmlCollectionMapping.Unwrapped, false).Should().BeTrue();
            var wrapped = new XmlSerializerOptions { DefaultCollectionMapping = XmlCollectionMapping.Wrapped };
            XmlMetadataServices.CanUseSerializeHandler(wrapped, null, null, XmlPropertyMapping.Element, XmlCollectionMapping.Wrapped, false).Should().BeTrue("the fast path was generated with a wrapper");
            FluentActions.Invoking(() => XmlMetadataServices.CanUseSerializeHandler(null!, null, null, XmlPropertyMapping.Element, XmlCollectionMapping.Unwrapped, false))
                .Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("options");
        }

        [TestMethod]
        public void CreateException_MakesAnExceptionWithTheMessage_AndRefusesNull()
        {
            var exception = XmlMetadataServices.CreateException("The value is refused.");
            exception.Message.Should().Be("The value is refused.");
            exception.Path.Should().BeNull();
            exception.LineNumber.Should().BeNull();
            FluentActions.Invoking(() => XmlMetadataServices.CreateException(null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("message");
        }

        [TestMethod]
        public void CustomConverter_ForTheType_IsUsedInPlaceOfTheMetadata()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, TypeInfoResolver = new MetadataResolver() };
            options.Converters.Add(new PersonNameConverter());
            XmlSerializer.Serialize(new Person { Name = "n", Age = 3 }, options).Should().Be("<Person>n</Person>");
        }

        [TestMethod]
        public void PropertyType_IsTheDeclaredTypeOfTheMember()
        {
            // The type is the one the member is declared with, whatever the member is converted as.
            static Dictionary<string, Type> Types(XmlTypeInfo info) => info.Properties.ToDictionary(property => property.Name.LocalName, property => property.PropertyType);

            var described = Types(new XmlSerializerOptions { TypeInfoResolver = new MetadataResolver() }.GetTypeInfo(typeof(MetadataOrder)));
            described["Id"].Should().Be(typeof(int));
            described["Lines"].Should().Be(typeof(List<MetadataLine>));
            described["Counts"].Should().Be(typeof(Dictionary<string, int>));

            var options = new XmlSerializerOptions { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance };
            var converted = Types(options.GetTypeInfo(typeof(MemberConverted)));
            converted["Hex"].Should().Be(typeof(int));
            converted["Maybe"].Should().Be(typeof(int?), "a nullable member is not unwrapped");
            converted["Joined"].Should().Be(typeof(List<int>));

            var typed = Types(options.GetTypeInfo(typeof(TypedElementFacets)));
            typed["Last"].Should().Be(typeof(object), "the element names Person, and the member is declared as object");
            typed["Count"].Should().Be(typeof(int?), "the element names int, and the member is declared as int?");

            Types(options.GetTypeInfo(typeof(Paragraph)))["Content"].Should().Be(typeof(List<XmlMixedContentItem>));
        }

        [TestMethod]
        public void TypeInfo_DescribesTheMembers()
        {
            var options = new XmlSerializerOptions { TypeInfoResolver = new MetadataResolver() };
            var info = options.GetTypeInfo(typeof(MetadataOrder));
            info.Should().BeAssignableTo<XmlTypeInfo<MetadataOrder>>();
            info.Properties.Should().HaveCount(7);
            info.Properties[0].Name.LocalName.Should().Be("Id");
            info.Properties[0].IsAttribute.Should().BeTrue();
            ((XmlTypeInfo<MetadataOrder>)info).CreateObject!().Should().BeOfType<MetadataOrder>();
            options.GetTypeInfo<MetadataLine>().CreateObject.Should().BeNull("it is created through a constructor with parameters");

            FluentActions.Invoking(() => XmlMetadataServices.CreateObjectInfo<Person>(null!, new XmlObjectInfoValues<Person>())).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("options");
            FluentActions.Invoking(() => XmlMetadataServices.CreateObjectInfo<Person>(options, null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("objectInfo");
            FluentActions.Invoking(() => XmlMetadataServices.CreateCollectionPropertyInfo<Person, List<int>, int>(null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("propertyInfo");
            FluentActions.Invoking(() => XmlMetadataServices.CreateNullablePropertyInfo<Person, int>(null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("propertyInfo");
            FluentActions.Invoking(() => XmlMetadataServices.CreateStructPropertyInfo<PopulatePoint, int>(null!)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("propertyInfo");
            FluentActions.Invoking(() => XmlMetadataServices.CreateObjectInfo(options, new XmlObjectInfoValues<MetadataLine> { ObjectWithParameterizedConstructorCreator = static args => new MetadataLine((int)args[0]!, (string)args[1]!) }))
                .Should().ThrowExactly<ArgumentException>().Which.Message.Should().Be(
                    "ObjectWithParameterizedConstructorCreator needs ConstructorParameterMetadataInitializer: the serializer has to know the parameters it fills. (Parameter 'objectInfo')");

            // A type with no members to describe is an empty element, and an abstract one is never created.
            var empty = XmlMetadataServices.CreateObjectInfo(new XmlSerializerOptions { OmitXmlDeclaration = true }, new XmlObjectInfoValues<Person> { ObjectCreator = static () => new Person(), PropertyMetadataInitializer = static _ => [] });
            empty.Properties.Should().BeEmpty();
            XmlSerializer.Serialize(new Person { Name = "n" }, empty).Should().Be("<Person/>");
            XmlMetadataServices.CreateObjectInfo(new XmlSerializerOptions(), new XmlObjectInfoValues<Person>()).CreateObject.Should().BeNull();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Runs the same work with types described by metadata and with types mapped through reflection, requires
        /// one result from both, and returns it. A failure is reported as its type and message.
        /// </summary>
        private static string Both(Func<XmlSerializerOptions, string> work, Action<XmlSerializerOptions>? configure = null)
        {
            string Run(IXmlTypeInfoResolver? resolver)
            {
                var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
                if (resolver is not null)
                {
                    options.TypeInfoResolver = resolver;
                }

                configure?.Invoke(options);
                try
                {
                    return work(options);
                }
                catch (Exception ex)
                {
                    return ex.GetType().Name + ": " + ex.Message;
                }
            }

            var fromMetadata = Run(new MetadataResolver());
            Run(null).Should().Be(fromMetadata, "the reflection resolver and the metadata go through one engine");
            return fromMetadata;
        }

        private static string Show(MetadataOrder order)
        {
            return string.Join("|",
                order.Id,
                order.Name ?? "null",
                string.Join(";", System.Linq.Enumerable.Select(order.Counts, pair => pair.Key + "=" + pair.Value)),
                order.Lines.Count + " lines",
                string.Join(",", order.Numbers),
                order.Origin.X + "," + order.Origin.Y,
                order.Revision,
                order.Note ?? "null");
        }

        #endregion

    }

}
