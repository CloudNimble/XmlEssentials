using System;
using System.Text;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Advanced;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Holds the converters that sample 35 registers to the contract the converter guide states: an empty element, a CDATA
    /// section, and text the converter rejects. What a real document meets is tested with the artifacts in
    /// <see cref="AdvancedSampleTests"/>.
    /// </summary>
    [TestClass]
    public class SampleConverterTests
    {

        #region Public Methods

        [TestMethod]
        public void CompactDateConverter_EmptyElement_ReadsDefault()
        {
            Read(new CompactDateConverter(), "<Due />").Should().Be(default(DateOnly));
        }

        [TestMethod]
        public void CompactDateConverter_InvalidAttribute_ThrowsXmlException()
        {
            var options = new XmlSerializerOptions();
            options.Converters.Add(new MoneyConverter());
            options.Converters.Add(new CompactDateConverter());

            var act = () => XmlSerializer.Deserialize<Invoice>(
                "<Invoice Issued=\"2026-03-20\"><Due>20260419</Due><Number>NW-1</Number><Total>1.00 USD</Total></Invoice>",
                options);

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'2026-03-20' is not a date in the form yyyyMMdd.");
        }

        [TestMethod]
        public void GeoPointConverter_EmptyElement_ReadsOrigin()
        {
            GeoPoint point = Read(new GeoPointConverter(), "<Location />");

            point.Latitude.Should().Be(0);
            point.Longitude.Should().Be(0);
        }

        [TestMethod]
        public void GeoPointConverter_EmptyLatitude_ReadsZero()
        {
            GeoPoint point = Read(new GeoPointConverter(), "<Location><Lat /><Lon>-122</Lon></Location>");

            point.Latitude.Should().Be(0);
            point.Longitude.Should().Be(-122);
        }

        [TestMethod]
        public void KebabCaseEnumConverterFactory_CanConvert_OnlyEnumerations()
        {
            var factory = new KebabCaseEnumConverterFactory();

            factory.CanConvert(typeof(Priority)).Should().BeTrue();
            factory.CanConvert(typeof(string)).Should().BeFalse();
            factory.CreateConverter(typeof(Priority), new XmlSerializerOptions()).Should().BeOfType<KebabCaseEnumConverter<Priority>>();
        }

        [TestMethod]
        public void KebabCaseEnumConverter_EmptyElement_ReadsDefault()
        {
            Read(new KebabCaseEnumConverter<Priority>(), "<Priority />").Should().Be(Priority.Normal);
        }

        [TestMethod]
        public void MoneyConverter_CDataAndComment_ReadsAmount()
        {
            Money value = Read(new MoneyConverter(), "<Total><!-- net 30 --><![CDATA[5.00 USD]]></Total>");

            value.Amount.Should().Be(5.00m);
            value.Currency.Should().Be("USD");
        }

        [TestMethod]
        public void MoneyConverter_EmptyElement_ReadsDefault()
        {
            Read(new MoneyConverter(), "<Total />").Should().Be(default(Money));
        }

        [TestMethod]
        public void MoneyConverter_MissingSpace_ThrowsXmlException()
        {
            var act = () => Read(new MoneyConverter(), "<Total>USD</Total>");

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'USD' is not an amount followed by a currency code.");
        }

        [TestMethod]
        public void MoneyConverter_NonNumericAmount_ThrowsXmlException()
        {
            var act = () => Read(new MoneyConverter(), "<Total>abc USD</Total>");

            act.Should().ThrowExactly<XmlException>().Which.Message.Should().Be("'abc USD' is not an amount followed by a currency code.");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reads <paramref name="xml"/> with <paramref name="converter"/>, starting on the root element, as the serializer
        /// calls a converter.
        /// </summary>
        /// <typeparam name="T">The converted type; every sample converter converts a value type.</typeparam>
        /// <param name="converter">The sample converter.</param>
        /// <param name="xml">The document whose root the converter reads.</param>
        /// <returns>The converted value.</returns>
        private static T Read<T>(XmlConverter<T> converter, string xml)
            where T : struct
        {
            var reader = new Utf8XmlReader(Encoding.UTF8.GetBytes(xml));
            reader.Read().Should().BeTrue();

            T value = converter.Read(ref reader, typeof(T), new XmlSerializerOptions());
            reader.TokenType.Should().Be(reader.IsEmptyElement ? XmlTokenType.StartElement : XmlTokenType.EndElement, "a converter leaves the reader on the last token of its element");

            return value;
        }

        #endregion

    }

}
