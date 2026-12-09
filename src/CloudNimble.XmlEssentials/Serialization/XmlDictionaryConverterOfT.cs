using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Reads and writes a dictionary. A string key that is an XML name becomes the name of the element that holds
    /// its value; any other key is written as a <c>Key</c> element followed by a <c>Value</c> element.
    /// </summary>
    /// <typeparam name="TDictionary">The dictionary type.</typeparam>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <remarks>
    /// Keys and values are read, held, and written as their own types, so neither is boxed. A member declared as
    /// <see cref="IDictionary{TKey, TValue}"/> or <see cref="IReadOnlyDictionary{TKey, TValue}"/> is read into a
    /// <see cref="Dictionary{TKey, TValue}"/>, and an immutable, frozen, or read-only dictionary is built from one. The key
    /// <c>Key</c> itself is written in the pair form, because an element named <c>Key</c> starts a pair when
    /// the document is read. A key and a value of a derived type are written and read as an item of a collection
    /// of their type is, with the same discriminator.
    /// </remarks>
    internal sealed class XmlDictionaryConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDictionary, TKey, TValue> : XmlConverter<TDictionary>
        where TDictionary : IEnumerable<KeyValuePair<TKey, TValue>>
        where TKey : notnull
    {

        #region Fields

        /// <summary>
        /// The longest key, in characters, that is written as a leaf element.
        /// </summary>
        internal const int MaxLeafKeyLength = 32;

        private static readonly bool s_canPopulate = XmlCollectionShape.CanPopulateDictionary<TDictionary, TKey, TValue>();
        private readonly Func<IDictionary<TKey, TValue>> _create;
        private readonly Func<IDictionary<TKey, TValue>, TDictionary> _finish;
        private readonly XmlTypeInfo<TKey> _keyInfo;

        /// <summary>
        /// The derived types of the key type, told apart by an attribute of the <c>Key</c> element. A key the
        /// element name tells apart has none here: the name of that element is always <c>Key</c>.
        /// </summary>
        private readonly XmlPolymorphism _keyPolymorphism;

        /// <summary>
        /// The value's converter when its text has a known longest length and needs no escaping, so that an
        /// entry is written in one reservation.
        /// </summary>
        private readonly XmlFormattedValueConverter<TValue>? _valueFormattedConverter;

        /// <summary>
        /// Whether each value is written by a converter that writes it whole, such as one a caller supplies, which
        /// <see cref="XmlReferenceHandler.IgnoreCycles"/> does not cut, as for an item of a collection.
        /// </summary>
        private readonly bool _valueHasOwnConverter;

        private readonly XmlTypeInfo<TValue> _valueInfo;

        /// <summary>
        /// The value's converter when it is one of the built-in scalar converters, which write one text value and nothing else.
        /// </summary>
        private readonly XmlValueConverter<TValue>? _valueLeafConverter;

        /// <summary>
        /// The derived types of the value type, and how they are told apart, bound as for an item of a collection of that type.
        /// </summary>
        private readonly XmlPolymorphism _valuePolymorphism;

        #endregion

        #region Constructors

        /// <summary>
        /// Creates the converter.
        /// </summary>
        /// <param name="options">The serializer options.</param>
        public XmlDictionaryConverter(XmlSerializerOptions options)
        {
            _create = XmlCollectionShape.CreateDictionaryFactory<TDictionary, TKey, TValue>(out _finish);
            _keyInfo = options.GetTypeInfo<TKey>();
            _valueInfo = options.GetTypeInfo<TValue>();
            _valueLeafConverter = _valueInfo.Converter as XmlValueConverter<TValue>;
            _valueFormattedConverter = _valueLeafConverter as XmlFormattedValueConverter<TValue>;
            _valueHasOwnConverter = _valueInfo is XmlConverterTypeInfo<TValue>;

            // A key and a value have the derived types of their type, as an item of a collection of that type has.
            // A converter of the type's own, such as one a caller supplies, is handed every value whole and writes
            // whatever type it is, as it is for an item of a collection that is the document element.
            var keyPolymorphism = _keyInfo is XmlConverterTypeInfo<TKey> ? XmlPolymorphism.None : XmlObjectBinder.BindPolymorphism(typeof(TKey), options);
            _keyPolymorphism = keyPolymorphism.Placement is XmlDiscriminatorPlacement.ElementName ? XmlPolymorphism.None : keyPolymorphism;
            _valuePolymorphism = _valueHasOwnConverter ? XmlPolymorphism.None : XmlObjectBinder.BindPolymorphism(typeof(TValue), options);
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public override TDictionary? Read(ref Utf8XmlReader reader, Type typeToConvert, XmlSerializerOptions options)
        {
            var map = _create();
            ReadEntries(ref reader, map);
            return _finish(map);
        }

        /// <inheritdoc />
        public override void Write(Utf8XmlWriter writer, TDictionary value, XmlSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(value);
            var policy = options.DictionaryKeyPolicy ?? options.PropertyNamingPolicy;
            if (value is Dictionary<TKey, TValue> dictionary)
            {
                foreach (var entry in dictionary)
                {
                    WriteEntry(writer, entry.Key, entry.Value, policy, options);
                }

                return;
            }

            foreach (var entry in value)
            {
                WriteEntry(writer, entry.Key, entry.Value, policy, options);
            }
        }

        #endregion

        #region Private Methods

        /// <inheritdoc />
        /// <remarks>
        /// Entries can be added to a dictionary declared as <see cref="IDictionary{TKey, TValue}"/>, or as a class
        /// that implements it and has a public parameterless constructor. An immutable, frozen or read-only
        /// dictionary cannot take them.
        /// </remarks>
        internal override bool CanPopulate => s_canPopulate;

        /// <inheritdoc />
        internal override void Populate(ref Utf8XmlReader reader, object existing, XmlSerializerOptions options)
        {
            if (existing is not IDictionary<TKey, TValue> { IsReadOnly: false } map)
            {
                throw new NotSupportedException($"The dictionary of type '{existing.GetType()}' is read-only and cannot be populated.");
            }

            ReadEntries(ref reader, map);
        }

        /// <summary>
        /// Reads the element <paramref name="reader"/> is on as a key or a value: as the derived type its
        /// discriminator attribute names, or as <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The key or the value type.</typeparam>
        /// <param name="reader">The reader, on the start tag.</param>
        /// <param name="polymorphism">The derived types of <typeparamref name="T"/>.</param>
        /// <param name="info">The type info of <typeparamref name="T"/>.</param>
        /// <returns>The key or the value, or <see langword="default"/> for a nil element.</returns>
        /// <remarks>
        /// An element is not looked up by its name here: it is the element of an entry, named for its key, or a
        /// <c>Key</c> or <c>Value</c> element. A value named for its type is read where a pair has its value.
        /// </remarks>
        internal static T? ReadDiscriminated<T>(ref Utf8XmlReader reader, XmlPolymorphism polymorphism, XmlTypeInfo<T> info)
        {
            return polymorphism.IsActive && polymorphism.Placement is not XmlDiscriminatorPlacement.ElementName
                ? (T?)polymorphism.ReadValue(ref reader, info)
                : info.ReadElement(ref reader);
        }

        /// <summary>
        /// Reads the entries of the element <paramref name="reader"/> is on into <paramref name="map"/>.
        /// </summary>
        /// <param name="reader">The reader, on the start tag of the dictionary.</param>
        /// <param name="map">The dictionary that takes the entries. An entry whose key it already holds is given the value that was read.</param>
        internal void ReadEntries(ref Utf8XmlReader reader, IDictionary<TKey, TValue> map)
        {
            if (!reader.IsEmptyElement)
            {
                string? entry = null;
                try
                {
                    while (reader.Read())
                    {
                        if (reader.TokenType is XmlTokenType.EndElement)
                        {
                            break;
                        }

                        if (reader.TokenType is not XmlTokenType.StartElement)
                        {
                            continue;
                        }

                        if (reader.LocalNameEquals("Key"u8))
                        {
                            entry = "Key";
                            var key = ReadDiscriminated(ref reader, _keyPolymorphism, _keyInfo);
                            TValue? value = default;
                            if (reader.Read() && reader.TokenType is XmlTokenType.StartElement)
                            {
                                if (reader.LocalNameEquals("Value"u8))
                                {
                                    entry = "Value";
                                    value = ReadDiscriminated(ref reader, _valuePolymorphism, _valueInfo);
                                }
                                else if (_valuePolymorphism.IsActive && _valuePolymorphism.Placement is XmlDiscriminatorPlacement.ElementName
                                    && _valuePolymorphism.FindByElementName(ref reader) is { } derived)
                                {
                                    // The value of a pair is named for its type when the element names the type.
                                    entry = "Value";
                                    value = (TValue?)_valuePolymorphism.ReadDerived(ref reader, derived);
                                }
                            }

                            entry = null;
                            if (key is not null)
                            {
                                map[key] = value!;
                            }

                            continue;
                        }

                        var name = Encoding.UTF8.GetString(reader.LocalNameSpan);
                        if (name is not TKey named)
                        {
                            throw XmlException.Create($"The element '{name}' is not an entry of a dictionary keyed by '{typeof(TKey)}'.");
                        }

                        // The element is named for the key, so it is never taken for the element of a derived type.
                        entry = name;
                        map[named] = ReadDiscriminated(ref reader, _valuePolymorphism, _valueInfo)!;
                        entry = null;
                    }
                }
                catch (XmlException ex)
                {
                    // The key or the value of an entry could not be read. An entry is an element named for its key.
                    reader.Locate(ex);
                    if (entry is not null)
                    {
                        ex.AddElement(entry);
                    }

                    throw;
                }
            }
        }

        /// <summary>
        /// Writes one entry: an element named for the key, or a <c>Key</c> and <c>Value</c> pair.
        /// </summary>
        /// <param name="writer">The writer.</param>
        /// <param name="key">The key.</param>
        /// <param name="value">The value.</param>
        /// <param name="policy">The naming policy applied to string keys, or null.</param>
        /// <param name="options">The serializer options.</param>
        /// <remarks>
        /// <para>
        /// A short key with a scalar value is written as a leaf element, as a scalar member of an object is: the
        /// start and end tags are built on the stack from the key, which <see cref="XmlCollectionShape.IsNcName"/>
        /// has just shown to be an ASCII NCName, and no element frame is pushed for it.
        /// </para>
        /// <para>
        /// A value of a derived type is written as an item of a collection of the value type is: with the
        /// discriminator attribute of its type, or, when the element name is the discriminator, under the name of
        /// its type. The element of an entry is named for its key, so such a value is written as a pair, and its
        /// element stands where <c>Value</c> would.
        /// </para>
        /// </remarks>
        internal void WriteEntry(Utf8XmlWriter writer, TKey key, TValue value, XmlNamingPolicy? policy, XmlSerializerOptions options)
        {
            if (!_valueHasOwnConverter && XmlConverterHelpers.ClosesCycle(value, options))
            {
                // A value reached from inside itself is written as a null value is, before a derived type could
                // name its element or a discriminator mark it.
                value = default!;
            }

            var derived = _valuePolymorphism.Derived.Length > 0 && !XmlConverterHelpers.IsNull(value)
                ? _valuePolymorphism.TryGetDerivedWrite(value!.GetType())
                : null;
            var namedForType = derived is not null && _valuePolymorphism.Placement is XmlDiscriminatorPlacement.ElementName;
            if (key is string text)
            {
                var mapped = policy is null ? text : policy.ConvertName(text);
                if (namedForType)
                {
                    // The key of the pair is the one the entry has for a value of the value type: the name of its
                    // element, which the policy made, or the key itself when that entry is a pair too.
                    WriteKey(writer, mapped != "Key" && XmlCollectionShape.IsNcName(mapped) ? (TKey)(object)mapped : key, options);
                    derived!.WriteStart(writer);
                    WriteValue(writer, value, derived, options);
                    return;
                }

                if (mapped != "Key")
                {
                    // A value that is formatted straight into the buffer is written with its tags in one step,
                    // which checks the key as it copies it. So the usual entry, a short key with a number or a
                    // date, has its key scanned once.
                    var leaf = writer.CurrentDepth > 0 && !XmlConverterHelpers.IsNull(value);
                    if (leaf && _valueFormattedConverter is not null && _valueFormattedConverter.TryWriteElement(writer, mapped, value, options))
                    {
                        return;
                    }

                    if (XmlCollectionShape.IsNcName(mapped))
                    {
                        if (leaf && _valueLeafConverter is not null && mapped.Length <= MaxLeafKeyLength)
                        {
                            WriteLeafEntry(writer, mapped, value, options);
                            return;
                        }

                        writer.WriteStartElement(mapped);
                        WriteValue(writer, value, derived, options);
                        return;
                    }
                }
            }

            WriteKey(writer, key, options);
            if (namedForType)
            {
                derived!.WriteStart(writer);
            }
            else
            {
                writer.WriteStartElement("Value"u8);
            }

            WriteValue(writer, value, derived, options);
        }

        /// <summary>
        /// Writes the <c>Key</c> element of a pair. A key of a derived type has the discriminator of its type, as
        /// an item of a collection of the key type has.
        /// </summary>
        /// <param name="writer">The writer.</param>
        /// <param name="key">The key.</param>
        /// <param name="options">The serializer options.</param>
        internal void WriteKey(Utf8XmlWriter writer, TKey key, XmlSerializerOptions options)
        {
            writer.WriteStartElement("Key"u8);
            if (_keyPolymorphism.Derived.Length > 0 && _keyPolymorphism.TryGetDerivedWrite(key.GetType()) is { } derived)
            {
                XmlConverterHelpers.WriteDiscriminator(writer, _keyPolymorphism.Placement, _keyPolymorphism.Utf8DiscriminatorAttributeName, derived.Discriminator);
                derived.WriteContent(writer, key);
            }
            else
            {
                _keyInfo.Converter.Write(writer, key, options);
            }

            writer.WriteEndElement();
        }

        /// <summary>
        /// Writes <c>&lt;name&gt;value&lt;/name&gt;</c> without an element frame.
        /// </summary>
        /// <param name="writer">The writer, inside an element.</param>
        /// <param name="name">The element name: an ASCII NCName of at most <see cref="MaxLeafKeyLength"/> characters.</param>
        /// <param name="value">The value, which is not null.</param>
        /// <param name="options">The serializer options.</param>
        internal void WriteLeafEntry(Utf8XmlWriter writer, string name, TValue value, XmlSerializerOptions options)
        {
            // The buffer holds "<<name>". The start tag is everything after the first byte; changing the
            // second byte to '/' then makes the whole buffer the end tag.
            Span<byte> tags = stackalloc byte[MaxLeafKeyLength + 3];
            tags = tags[..(name.Length + 3)];
            tags[0] = (byte)'<';
            tags[1] = (byte)'<';
            for (var i = 0; i < name.Length; i++)
            {
                tags[i + 2] = (byte)name[i];
            }

            tags[^1] = (byte)'>';
            writer.WriteLeafStart(tags[1..]);
            _valueLeafConverter!.WriteValue(writer, value, options);
            tags[1] = (byte)'/';
            writer.WriteLeafEnd(tags);
        }

        /// <summary>
        /// Writes a value and closes the element that holds it. A null value marks the element <c>xsi:nil="true"</c>.
        /// </summary>
        /// <param name="writer">The writer, inside the start tag of the element that holds the value.</param>
        /// <param name="value">The value.</param>
        /// <param name="derived">The derived type the value is written as, or null to write it as the value type.</param>
        /// <param name="options">The serializer options.</param>
        internal void WriteValue(Utf8XmlWriter writer, TValue value, XmlDerivedBinding? derived, XmlSerializerOptions options)
        {
            if (XmlConverterHelpers.IsNull(value))
            {
                // A null value is an entry marked nil. Without the mark a null string would read back as an
                // empty one, and a null number would not read at all.
                writer.WriteNilValue();
            }
            else if (derived is not null)
            {
                // An element named for the derived type needs no discriminator; the attributes write theirs.
                XmlConverterHelpers.WriteDiscriminator(writer, _valuePolymorphism.Placement, _valuePolymorphism.Utf8DiscriminatorAttributeName, derived.Discriminator);
                derived.WriteContent(writer, value);
            }
            else
            {
                _valueInfo.Converter.Write(writer, value, options);
            }

            writer.WriteEndElement();
        }

        #endregion

    }

}
