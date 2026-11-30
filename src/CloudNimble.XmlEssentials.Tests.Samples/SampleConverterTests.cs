using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Advanced;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

	/// <summary>
	/// Drives the converters the samples register, including empty elements, unknown children, CDATA, and rejected text.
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
			var options = InvoiceOptions();
			FluentActions.Invoking(() => XmlSerializer.Deserialize<Invoice>(
					"<Invoice Issued=\"not-a-day\"><Due>20261223</Due><Number>INV-1</Number><Total>1.00 USD</Total></Invoice>",
					options))
				.Should().Throw<XmlException>()
				.WithMessage("'not-a-day' is not a date in the form yyyyMMdd.");
		}

		[TestMethod]
		public void GeoPointConverter_EmptyElement_ReadsOrigin()
		{
			Warehouse? warehouse = XmlSerializer.Deserialize<Warehouse>(
				"<Warehouse><Location /><Name>Empty</Name></Warehouse>");
			warehouse!.Name.Should().Be("Empty");
			warehouse.Location.Latitude.Should().Be(0);
			warehouse.Location.Longitude.Should().Be(0);
		}

		[TestMethod]
		public void GeoPointConverter_EmptyLatitudeAndUnknownChild_SkipsAndReadsLongitude()
		{
			Warehouse? warehouse = XmlSerializer.Deserialize<Warehouse>(
				"<Warehouse><Location><Lat /><Lon>-122</Lon><Alt>10</Alt></Location><Name>West</Name></Warehouse>");
			warehouse!.Name.Should().Be("West");
			warehouse.Location.Latitude.Should().Be(0);
			warehouse.Location.Longitude.Should().Be(-122);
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
		public void KebabCaseEnumConverter_UnknownName_ThrowsXmlException()
		{
			var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
			options.Converters.Add(new KebabCaseEnumConverterFactory());
			FluentActions.Invoking(() => XmlSerializer.Deserialize<OrderTracking>(
					"<OrderTracking><OrderId>1</OrderId><Priority>nope</Priority><Status>ready-to-ship</Status></OrderTracking>",
					options))
				.Should().Throw<XmlException>()
				.WithMessage("'nope' is not a value of Priority.");
		}

		[TestMethod]
		public void MoneyConverter_CDataAndComment_ReadsAmount()
		{
			Read(new MoneyConverter(), "<Total><!-- note --><![CDATA[5.00 USD]]></Total>").Amount.Should().Be(5.00m);
		}

		[TestMethod]
		public void MoneyConverter_EmptyElement_ReadsDefault()
		{
			Money value = Read(new MoneyConverter(), "<Total />");
			value.Amount.Should().Be(0m);
		}

		[TestMethod]
		public void MoneyConverter_MissingSpace_ThrowsXmlException()
		{
			FluentActions.Invoking(() => Read(new MoneyConverter(), "<Total>USD</Total>"))
				.Should().Throw<XmlException>()
				.WithMessage("'USD' is not an amount followed by a currency code.");
		}

		[TestMethod]
		public void MoneyConverter_NonNumericAmount_ThrowsXmlException()
		{
			FluentActions.Invoking(() => Read(new MoneyConverter(), "<Total>abc USD</Total>"))
				.Should().Throw<XmlException>()
				.WithMessage("'abc USD' is not an amount followed by a currency code.");
		}

		#endregion

		#region Private Methods

		/// <summary>
		/// Options that match <see cref="CloudNimble.XmlEssentials.Samples.CustomConverters.Run"/>.
		/// </summary>
		/// <returns>Serializer options with the sample money and date converters.</returns>
		private static XmlSerializerOptions InvoiceOptions()
		{
			var options = new XmlSerializerOptions { OmitXmlDeclaration = true };
			options.Converters.Add(new MoneyConverter());
			options.Converters.Add(new CompactDateConverter());
			return options;
		}

		/// <summary>
		/// Reads <paramref name="xml"/> with <paramref name="converter"/>, starting on the root element.
		/// </summary>
		/// <typeparam name="T">The converted type.</typeparam>
		/// <param name="converter">The sample converter.</param>
		/// <param name="xml">The document whose root the converter reads.</param>
		/// <returns>The converted value.</returns>
		private static T Read<T>(XmlConverter<T> converter, string xml)
		{
			var reader = new Utf8XmlReader(System.Text.Encoding.UTF8.GetBytes(xml));
			reader.Read().Should().BeTrue();

			return converter.Read(ref reader, typeof(T), new XmlSerializerOptions())!;
		}

		#endregion

	}

}
