using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.Converters;
using CloudNimble.XmlEssentials.Tests.POCOs;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// A member marked <see cref="XmlCDataAttribute"/> holds, in CDATA, the text it would hold as
    /// <see cref="XmlTextAttribute"/>: what its converter writes, in the schema form and whatever the culture of the
    /// thread, so it reads back as the same value.
    /// </summary>
    [TestClass]
    public class XmlSerializerCDataTests
    {

        #region Fields

        private static readonly XmlSerializerOptions Bare = new() { OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void CData_HoldsTheTextOfEveryScalar_WhateverTheCulture()
        {
            var lines = InCommaCulture(() => new[]
            {
                Line(true),
                Line((byte)200),
                Line((sbyte)-5),
                Line((short)-300),
                Line((ushort)60000),
                Line(-7),
                Line(4000000000u),
                Line(-9000000000L),
                Line(18000000000000000000UL),
                Line((Int128)long.MaxValue * 10),
                Line((UInt128)ulong.MaxValue * 10),
                Line(BigInteger.Parse("-12345678901234567890", CultureInfo.InvariantCulture)),
                Line((Half)1.5),
                Line(1.5f),
                Line(1.5),
                Line(double.NaN),
                Line(1234.5m),
                Line('x'),
                Line(new Guid("d1b6c0f2-3a4b-4c5d-8e9f-0a1b2c3d4e5f")),
                Line(new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc)),
                Line(new DateTime(2026, 3, 14, 9, 30, 0, 250, DateTimeKind.Unspecified)),
                Line(new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.FromHours(2))),
                Line(new DateOnly(2026, 3, 14)),
                Line(new TimeOnly(9, 30, 15)),
                Line(new TimeSpan(1, 2, 3, 4, 500)),
                Line(new byte[] { 1, 2, 3 }),
                Line(new Memory<byte>([1, 2, 3])),
                Line(new ReadOnlyMemory<byte>([4, 5, 6])),
                Line(new Uri("http://example.com/a?b=1&c=2")),
                Line(new Version(1, 2, 3)),
                Line(ParcelStatus.Created),
                Line((int?)5),
                Line((double?)2.5),
                Line((DateTime?)new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc)),
                Line((ParcelStatus?)ParcelStatus.Created),
                Line("a<b&c"),
            });

            // The first document holds the value as CDATA, the second as text; the CDATA reads back as the value.
            string.Join("\n", lines).Should().Be(string.Join("\n",
                "<v><![CDATA[true]]></v> <v>true</v> reads back",
                "<v><![CDATA[200]]></v> <v>200</v> reads back",
                "<v><![CDATA[-5]]></v> <v>-5</v> reads back",
                "<v><![CDATA[-300]]></v> <v>-300</v> reads back",
                "<v><![CDATA[60000]]></v> <v>60000</v> reads back",
                "<v><![CDATA[-7]]></v> <v>-7</v> reads back",
                "<v><![CDATA[4000000000]]></v> <v>4000000000</v> reads back",
                "<v><![CDATA[-9000000000]]></v> <v>-9000000000</v> reads back",
                "<v><![CDATA[18000000000000000000]]></v> <v>18000000000000000000</v> reads back",
                "<v><![CDATA[92233720368547758070]]></v> <v>92233720368547758070</v> reads back",
                "<v><![CDATA[184467440737095516150]]></v> <v>184467440737095516150</v> reads back",
                "<v><![CDATA[-12345678901234567890]]></v> <v>-12345678901234567890</v> reads back",
                "<v><![CDATA[1.5]]></v> <v>1.5</v> reads back",
                "<v><![CDATA[1.5]]></v> <v>1.5</v> reads back",
                "<v><![CDATA[1.5]]></v> <v>1.5</v> reads back",
                "<v><![CDATA[NaN]]></v> <v>NaN</v> reads back",
                "<v><![CDATA[1234.5]]></v> <v>1234.5</v> reads back",
                "<v><![CDATA[x]]></v> <v>x</v> reads back",
                "<v><![CDATA[d1b6c0f2-3a4b-4c5d-8e9f-0a1b2c3d4e5f]]></v> <v>d1b6c0f2-3a4b-4c5d-8e9f-0a1b2c3d4e5f</v> reads back",
                "<v><![CDATA[2026-03-14T09:30:00Z]]></v> <v>2026-03-14T09:30:00Z</v> reads back",
                "<v><![CDATA[2026-03-14T09:30:00.25]]></v> <v>2026-03-14T09:30:00.25</v> reads back",
                "<v><![CDATA[2026-03-14T09:30:00+02:00]]></v> <v>2026-03-14T09:30:00+02:00</v> reads back",
                "<v><![CDATA[2026-03-14]]></v> <v>2026-03-14</v> reads back",
                "<v><![CDATA[09:30:15]]></v> <v>09:30:15</v> reads back",
                "<v><![CDATA[P1DT2H3M4.5S]]></v> <v>P1DT2H3M4.5S</v> reads back",
                "<v><![CDATA[AQID]]></v> <v>AQID</v> reads back",
                "<v><![CDATA[AQID]]></v> <v>AQID</v> reads back",
                "<v><![CDATA[BAUG]]></v> <v>BAUG</v> reads back",
                "<v><![CDATA[http://example.com/a?b=1&c=2]]></v> <v>http://example.com/a?b=1&amp;c=2</v> reads back",
                "<v><![CDATA[1.2.3]]></v> <v>1.2.3</v> reads back",
                "<v><![CDATA[Created]]></v> <v>Created</v> reads back",
                "<v><![CDATA[5]]></v> <v>5</v> reads back",
                "<v><![CDATA[2.5]]></v> <v>2.5</v> reads back",
                "<v><![CDATA[2026-03-14T09:30:00Z]]></v> <v>2026-03-14T09:30:00Z</v> reads back",
                "<v><![CDATA[Created]]></v> <v>Created</v> reads back",
                "<v><![CDATA[a<b&c]]></v> <v>a&lt;b&amp;c</v> reads back"));
        }

        [TestMethod]
        public void CData_InXml11_HoldsTheTextOfTheValue()
        {
            var options = new XmlSerializerOptions { XmlVersion = XmlVersion.Version11 };
            InCommaCulture(() => XmlSerializer.Serialize(new CDataOf<double> { Value = 1.5 }, options))
                .Should().Be("<?xml version=\"1.1\" encoding=\"utf-8\"?><v><![CDATA[1.5]]></v>");
            XmlSerializer.Deserialize<CDataOf<double>>("<?xml version=\"1.1\" encoding=\"utf-8\"?><v><![CDATA[1.5]]></v>", options)!.Value.Should().Be(1.5);
        }

        [TestMethod]
        [DataRow(XmlVersion.Version10, "Illegal character in XML value. Path: /v.", DisplayName = "XML 1.0")]
        [DataRow(XmlVersion.Version11, "Illegal character in a comment, CDATA section, or processing instruction. Path: /v.", DisplayName = "XML 1.1")]
        public void CData_WithACharacterOnlyAReferenceCanHold_IsRefused(XmlVersion version, string expected)
        {
            // U+0001 is no character in XML 1.0, and in XML 1.1 it can be written only as a reference, which a CDATA
            // section does not have. The converter's text is written in the version of the document, so XML 1.0 refuses
            // the character as text does, and XML 1.1 refuses it as CDATA.
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true, XmlVersion = version };
            options.Converters.Add(new ShoutingStringConverter());
            FluentActions.Invoking(() => XmlSerializer.Serialize(new CDataOf<string> { Value = "a\u0001b" }, options))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(expected);
        }

        [TestMethod]
        public void CData_OfAConvertedString_HoldsWhatTheConverterWrites()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            options.Converters.Add(new ShoutingStringConverter());

            // The text the converter writes is escaped as text, and the CDATA section holds it as it is.
            XmlSerializer.Serialize(new CDataOf<string> { Value = "a<b&c]]>d" }, options).Should().Be("<v><![CDATA[A<B&C]]]]><![CDATA[>D]]></v>");
            XmlSerializer.Serialize(new TextOf<string> { Value = "a<b&c]]>d" }, options).Should().Be("<v>A&lt;B&amp;C]]&gt;D</v>");
        }

        [TestMethod]
        public void CData_OfAConverterThatWritesSections_HoldsTheirText()
        {
            // The converter writes CDATA itself, in two sections; the member's section holds their text, cut again where
            // it holds the terminator, and reads back as the string.
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            options.Converters.Add(new SectionedCDataConverter());

            var xml = XmlSerializer.Serialize(new CDataOf<string> { Value = "a]]>b" }, options);
            xml.Should().Be("<v><![CDATA[a]]]]><![CDATA[>b]]></v>");
            XmlSerializer.Deserialize<CDataOf<string>>(xml, options)!.Value.Should().Be("a]]>b");
        }

        [TestMethod]
        public void CData_OfAConverterThatWritesNothing_IsAnEmptySection()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            options.Converters.Add(new ShoutingStringConverter());

            XmlSerializer.Serialize(new CDataOf<string> { Value = "" }, options).Should().Be("<v><![CDATA[]]></v>");
        }

        [TestMethod]
        public void CData_WithAConverterOfItsOwn_HoldsWhatTheConverterWrites()
        {
            XmlSerializer.Serialize(new CDataHex { Value = 255 }, Bare).Should().Be("<v><![CDATA[ff]]></v>");
            XmlSerializer.Deserialize<CDataHex>("<v><![CDATA[ff]]></v>", Bare)!.Value.Should().Be(255);
        }

        [TestMethod]
        public void CData_WithAnOptionsConverter_HoldsWhatTheConverterWrites()
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            options.Converters.Add(new NegatingIntConverter());
            XmlSerializer.Serialize(new CDataNumber { Value = 7 }, options).Should().Be("<CDataNumber><![CDATA[-7]]></CDataNumber>");
        }

        [TestMethod]
        [DataRow(XmlTokenType.StartElement, DisplayName = "an element")]
        [DataRow(XmlTokenType.Attribute, DisplayName = "an attribute")]
        [DataRow(XmlTokenType.Comment, DisplayName = "a comment")]
        [DataRow(XmlTokenType.ProcessingInstruction, DisplayName = "a processing instruction")]
        public void CData_WhoseConverterWritesMarkup_IsRefused(XmlTokenType markup)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
            options.Converters.Add(new MarkupInt32Converter(markup));
            FluentActions.Invoking(() => XmlSerializer.Serialize(new CDataNumber { Value = 7 }, options))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(
                    $"The converter 'CloudNimble.XmlEssentials.Tests.Converters.MarkupInt32Converter' wrote {markup} content for an [XmlCDataAttribute] member, and a CDATA section can hold only text. Path: /CDataNumber.");
        }

        [TestMethod]
        [DataRow("<v><![CDATA[ 8 ]]></v>", 8.0, DisplayName = "with whitespace round it")]
        [DataRow("<v>\n  <![CDATA[8]]>\n</v>", 8.0, DisplayName = "with whitespace round the section")]
        [DataRow("<v><![CDATA[1.]]><![CDATA[5]]></v>", 1.5, DisplayName = "in two sections")]
        [DataRow("<v>1<![CDATA[.]]>5</v>", 1.5, DisplayName = "in text and a section")]
        [DataRow("<v>1.5</v>", 1.5, DisplayName = "as text")]
        public void CData_IsReadAsTheTextOfTheElement(string document, double expected)
        {
            InCommaCulture(() => XmlSerializer.Deserialize<CDataOf<double>>(document, Bare)!.Value).Should().Be(expected);
            InCommaCulture(() => XmlSerializer.Deserialize<TextOf<double>>(document, Bare)!.Value).Should().Be(expected);
        }

        [TestMethod]
        public void CData_InTheCultureForm_IsRefusedAsTextIs()
        {
            FluentActions.Invoking(() => XmlSerializer.Deserialize<CDataOf<double>>("<v><![CDATA[1,5]]></v>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be("The value is not a valid double. Path: /v/text() | LineNumber: 1 | BytePositionInLine: 23.");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Runs <paramref name="work"/> on a culture that writes <c>1,5</c> for 1.5 and <c>14.03.2026 09:30:00</c> for
        /// a date, as many cultures do, and puts the culture of the thread back after.
        /// </summary>
        /// <typeparam name="T">The type of the result.</typeparam>
        /// <param name="work">The work.</param>
        /// <returns>The result of the work.</returns>
        /// <remarks>
        /// The culture is made from the invariant culture, so the test does not depend on the culture data of the
        /// machine it runs on.
        /// </remarks>
        private static T InCommaCulture<T>(Func<T> work)
        {
            var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            comma.NumberFormat.NumberDecimalSeparator = ",";
            comma.NumberFormat.NumberGroupSeparator = ".";
            comma.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = comma;
            try
            {
                return work();
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        /// <summary>
        /// Writes <paramref name="value"/> as CDATA and as text, and reads the CDATA back.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <returns>Both documents, and whether the CDATA read back as the value, or why it could not be read.</returns>
        private static string Line<T>(T value)
        {
            var cdata = XmlSerializer.Serialize(new CDataOf<T> { Value = value }, Bare);
            var text = XmlSerializer.Serialize(new TextOf<T> { Value = value }, Bare);
            try
            {
                var read = XmlSerializer.Deserialize<CDataOf<T>>(cdata, Bare)!.Value;
                return cdata + " " + text + " " + (Same(value, read) ? "reads back" : "reads back as " + read);
            }
            catch (XmlException ex)
            {
                return cdata + " " + text + " " + ex.Message;
            }
        }

        /// <summary>
        /// Returns whether a value read back is the value that was written, bytes by their content.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="written">The value written.</param>
        /// <param name="read">The value read back.</param>
        /// <returns><see langword="true"/> when they are the same.</returns>
        private static bool Same<T>(T written, T? read)
        {
            return (written, read) switch
            {
                (byte[] a, byte[] b) => a.SequenceEqual(b),
                (Memory<byte> a, Memory<byte> b) => a.Span.SequenceEqual(b.Span),
                (ReadOnlyMemory<byte> a, ReadOnlyMemory<byte> b) => a.Span.SequenceEqual(b.Span),
                (DateTime a, DateTime b) => a == b && a.Kind == b.Kind,
                _ => EqualityComparer<T>.Default.Equals(written, read),
            };
        }

        #endregion

    }

}
