using System;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.Converters
{

    /// <summary>
    /// The nullable form of <see cref="NegatingIntConverter"/>, which generated metadata uses when the member is
    /// <see cref="int?"/> and the caller supplied a converter for that type.
    /// </summary>
    public sealed class NegatingNullableIntConverter : XmlConverter<int?>
    {

        #region Public Methods

        /// <inheritdoc />
        public override int? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            return -XmlSerializerOptions.Default.GetTypeInfo<int>().Converter.Read(ref reader, typeof(int), options);
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, int? value, XmlSerializerOptions options)
        {
            writer.WriteNumberValue(-value.GetValueOrDefault());
        }

        #endregion

    }

}
