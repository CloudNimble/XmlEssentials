using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Shared helpers for built-in converters and <see cref="XmlSerializer"/>.
    /// </summary>
    internal static class XmlConverterHelpers
    {

        #region Private Methods

        /// <summary>
        /// Returns whether <paramref name="value"/> is null, without boxing a <see cref="Nullable{T}"/>.
        /// </summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="value">The value.</param>
        /// <returns><see langword="true"/> for a null reference or a <see cref="Nullable{T}"/> with no value.</returns>
        /// <remarks>
        /// <c>value is null</c> on a type parameter is compiled as a box and a null test. The JIT usually removes the
        /// box for a <see cref="Nullable{T}"/>, but not always: with profile-guided inlining it stayed, and writing a
        /// list of 1,000 <c>int?</c> allocated 24,000 bytes. The comparer never boxes.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsNull<T>([NotNullWhen(false)] T? value)
        {
            return typeof(T).IsValueType
                ? default(T) is null && EqualityComparer<T>.Default.Equals(value, default!)
                : value is null;
        }

        /// <summary>
        /// Returns whether writing <paramref name="value"/> where it is held would close a cycle that
        /// <see cref="XmlReferenceHandler.IgnoreCycles"/> leaves out.
        /// </summary>
        /// <typeparam name="T">The declared type of the place that holds the value.</typeparam>
        /// <param name="value">The value of a member or an item of a collection.</param>
        /// <param name="options">The serializer options.</param>
        /// <returns>
        /// <see langword="true"/> when <paramref name="value"/> is an object that is still being written, so it was
        /// reached from inside itself; <see langword="false"/> otherwise, and always when no reference handler is set.
        /// </returns>
        /// <remarks>
        /// The place that holds the value asks before it writes anything, and writes what it writes for null, as
        /// <c>ReferenceHandler.IgnoreCycles</c> in <c>System.Text.Json</c> does: the ignore condition, the nil rules of
        /// the member and <see cref="XmlSerializerOptions.RespectNullableAnnotations"/> apply as they do to a null,
        /// and no derived type names the element or marks it with a discriminator. A place whose converter writes the
        /// value whole, such as a custom converter, does not ask, as System.Text.Json does not cut a value for such a
        /// converter. A value of a dictionary, and an object a custom converter hands to the object converter, is cut
        /// by the object converter, which marks the element it is given <c>xsi:nil</c>. A value type is copied
        /// wherever it is held, so it is never part of a cycle.
        /// </remarks>
        internal static bool ClosesCycle<T>(T value, XmlSerializerOptions options)
        {
            return !typeof(T).IsValueType
                && value is not null
                && options.ReferenceHandler is not null
                && XmlReferenceScope.Current is XmlIgnoreCyclesReferenceResolver cycles
                && cycles.IsOpen(value);
        }

        /// <summary>
        /// Copies <paramref name="segment"/> to the end of the pooled buffer, renting or growing it first.
        /// </summary>
        /// <param name="segment">The run to add.</param>
        /// <param name="rented">The pooled buffer, or null when nothing has been copied yet.</param>
        /// <param name="length">The number of bytes used in <paramref name="rented"/>.</param>
        /// <param name="content">The run held as a slice of the input, copied in first when the buffer is rented.</param>
        internal static void CopyContent(ReadOnlySpan<byte> segment, ref byte[]? rented, ref int length, ReadOnlySpan<byte> content)
        {
            if (rented is null || rented.Length - length < segment.Length)
            {
                var grown = ArrayPool<byte>.Shared.Rent(Math.Max(256, (content.Length + length + segment.Length) * 2));
                if (rented is null)
                {
                    content.CopyTo(grown);
                    length = content.Length;
                }
                else
                {
                    rented.AsSpan(0, length).CopyTo(grown);
                    ArrayPool<byte>.Shared.Return(rented);
                }

                rented = grown;
            }

            segment.CopyTo(rented.AsSpan(length));
            length += segment.Length;
        }

        /// <summary>
        /// Advances to the next start tag, skipping the declaration, comments, and processing instructions.
        /// </summary>
        /// <param name="reader">The reader.</param>
        internal static void MoveToStartElement(ref Utf8XmlReader reader)
        {
            if (!TryMoveToStartElement(ref reader))
            {
                throw XmlException.Create("Expected a start element.");
            }
        }

        /// <summary>
        /// Reads the character content of the element <paramref name="reader"/> is on and leaves the reader on
        /// its end tag.
        /// </summary>
        /// <param name="reader">The reader, on a start tag.</param>
        /// <param name="rented">
        /// Set when the content had to be copied; the caller returns it to <see cref="ArrayPool{T}.Shared"/>
        /// after using the result.
        /// </param>
        /// <param name="content">The content: every text and CDATA section joined, with comments and processing instructions left out.</param>
        /// <returns>
        /// <see langword="false"/> when the reader's block ended before the end tag, which can only happen
        /// when the reader is not on its final block. The reader is then part way through the element.
        /// </returns>
        /// <remarks>
        /// The usual element holds one run of text that needs no decoding, and that run is returned as a slice
        /// of the input. Only content split by a comment, a processing instruction, or a CDATA boundary, or
        /// holding a character or entity reference, is copied.
        /// </remarks>
        internal static bool TryReadContent(ref Utf8XmlReader reader, ref byte[]? rented, out ReadOnlySpan<byte> content)
        {
            content = default;
            if (reader.IsEmptyElement)
            {
                return true;
            }

            if (reader.TryReadLeafContent(out content))
            {
                return true;
            }

            var length = 0;
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case XmlTokenType.EndElement:
                        content = rented is null ? content : rented.AsSpan(0, length);
                        return true;
                    case XmlTokenType.Text:
                    case XmlTokenType.CData:
                        if (rented is null && content.IsEmpty && (!reader.ValueIsEscaped || reader.IsEndTagNext))
                        {
                            content = reader.ValueSpan;
                        }
                        else
                        {
                            CopyContent(reader.ValueSpan, ref rented, ref length, content);
                        }

                        break;
                    case XmlTokenType.Comment:
                    case XmlTokenType.ProcessingInstruction:
                        break;
                    default:
                        throw XmlException.Create($"Unexpected {reader.TokenType} in simple content.");
                }
            }

            return false;
        }

        /// <summary>
        /// Advances to the next start tag if one exists.
        /// </summary>
        /// <param name="reader">The reader.</param>
        /// <returns><see langword="true"/> when the reader is on a start tag.</returns>
        internal static bool TryMoveToStartElement(ref Utf8XmlReader reader)
        {
            while (reader.TokenType is not XmlTokenType.StartElement)
            {
                if (!reader.Read())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Writes an attribute start tag for <paramref name="name"/>.
        /// </summary>
        /// <param name="writer">The writer.</param>
        /// <param name="name">The qualified name.</param>
        internal static void WriteStartAttribute(Utf8XmlWriter writer, XmlName name)
        {
            if (name.Prefix.Length > 0 || name.NamespaceUri.Length > 0)
            {
                writer.WriteStartAttribute(name.Prefix.Length > 0 ? name.Prefix : null, name.LocalName, name.NamespaceUri);
                return;
            }

            writer.WriteStartAttribute(name.LocalName);
        }

        /// <summary>
        /// Writes <paramref name="value"/> as CDATA: the text <paramref name="converter"/> writes for it as the content
        /// of an element, in as many sections as it takes.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="writer">The writer, inside an element.</param>
        /// <param name="converter">The converter the value is written with as text.</param>
        /// <param name="value">The value.</param>
        /// <param name="options">The serializer options.</param>
        /// <exception cref="XmlException">
        /// The converter writes markup (an attribute, an element, a comment or a processing instruction), which a
        /// CDATA section cannot hold; or the text holds a character that cannot appear in a CDATA section.
        /// </exception>
        /// <remarks>
        /// A CDATA section holds the same text the member would hold as <see cref="XmlTextAttribute"/>, so it is
        /// read back by the same converter. The converter writes to a writer of its own, in the XML version of
        /// <paramref name="writer"/>, and the text it wrote is read back from that document with its references
        /// expanded. Nothing is written to <paramref name="writer"/> until the whole text is known to fit in CDATA.
        /// A string the built-in converter writes is that string, so it is written as it is.
        /// </remarks>
        internal static void WriteCData<T>(Utf8XmlWriter writer, XmlConverter<T> converter, T value, XmlSerializerOptions options)
        {
            if (converter is XmlStringConverter && value is string text)
            {
                WriteCDataSections(writer, text);
                return;
            }

            // A writer that fails part way is given back without checking that its elements were closed, so the
            // caller gets the converter's exception.
            var buffer = new ArrayBufferWriter<byte>();
            var scratch = XmlWriterCache.Rent(new XmlWriterOptions { Version = writer.Options.Version }, buffer);
            try
            {
                scratch.WriteStartElement("text"u8);
                converter.Write(scratch, value, options);
                scratch.WriteEndElement();
                scratch.Flush();
            }
            finally
            {
                XmlWriterCache.Return(scratch, null);
            }

            // The declaration names the version, so the reader expands references by the same rules.
            var reader = new Utf8XmlReader(buffer.WrittenSpan, new XmlReaderOptions { MaxTextByteCount = int.MaxValue });
            MoveToStartElement(ref reader);
            if (reader.HasAttributes)
            {
                throw MarkupInCData(converter, XmlTokenType.Attribute);
            }

            // The scratch document was written whole, so every Read finds a token, the last of them the end tag.
            var content = new ArrayBufferWriter<byte>();
            if (!reader.IsEmptyElement)
            {
                reader.Read();
                while (reader.TokenType is not XmlTokenType.EndElement)
                {
                    if (reader.TokenType is not (XmlTokenType.Text or XmlTokenType.CData))
                    {
                        throw MarkupInCData(converter, reader.TokenType);
                    }

                    content.Write(reader.ValueSpan);
                    reader.Read();
                }
            }

            writer.ValidateContentChars(content.WrittenSpan);
            WriteCDataSections(writer, content.WrittenSpan);
        }

        /// <summary>
        /// Writes <paramref name="text"/> as CDATA, in as many sections as it takes.
        /// </summary>
        /// <param name="writer">The writer, inside an element.</param>
        /// <param name="text">The text.</param>
        /// <remarks>
        /// A section ends at the first <c>]]&gt;</c>, so text that holds one is cut between the brackets and the
        /// angle bracket. The sections are adjacent, and a reader gives their text back as one value.
        /// </remarks>
        internal static void WriteCDataSections(Utf8XmlWriter writer, ReadOnlySpan<char> text)
        {
            int terminator;
            while ((terminator = text.IndexOf("]]>")) >= 0)
            {
                writer.WriteCData(text[..(terminator + 2)]);
                text = text[(terminator + 2)..];
            }

            writer.WriteCData(text);
        }

        /// <summary>
        /// Writes UTF-8 <paramref name="utf8"/> as CDATA, in as many sections as it takes.
        /// </summary>
        /// <param name="writer">The writer, inside an element.</param>
        /// <param name="utf8">The text, as UTF-8.</param>
        /// <remarks>
        /// The text is cut as <see cref="WriteCDataSections(Utf8XmlWriter, ReadOnlySpan{char})"/> cuts it.
        /// </remarks>
        internal static void WriteCDataSections(Utf8XmlWriter writer, ReadOnlySpan<byte> utf8)
        {
            int terminator;
            while ((terminator = utf8.IndexOf("]]>"u8)) >= 0)
            {
                writer.WriteCData(utf8[..(terminator + 2)]);
                utf8 = utf8[(terminator + 2)..];
            }

            writer.WriteCData(utf8);
        }

        /// <summary>
        /// Creates the exception for a converter that wrote markup where a CDATA section can hold only text.
        /// </summary>
        /// <typeparam name="T">The type the converter converts.</typeparam>
        /// <param name="converter">The converter.</param>
        /// <param name="token">What the converter wrote.</param>
        /// <returns>The exception.</returns>
        internal static XmlException MarkupInCData<T>(XmlConverter<T> converter, XmlTokenType token)
        {
            return XmlException.Create($"The converter '{converter.GetType()}' wrote {token} content for an [{nameof(XmlCDataAttribute)}] member, and a CDATA section can hold only text.");
        }

        /// <summary>
        /// Writes the derived-type discriminator on the open start tag.
        /// </summary>
        /// <param name="writer">The writer, on an open start tag.</param>
        /// <param name="placement">Where the discriminator is written.</param>
        /// <param name="utf8AttributeName">The discriminator attribute local name when placement is attribute.</param>
        /// <param name="discriminator">The discriminator value.</param>
        internal static void WriteDiscriminator(Utf8XmlWriter writer, XmlDiscriminatorPlacement placement, byte[] utf8AttributeName, string discriminator)
        {
            if (placement is XmlDiscriminatorPlacement.Attribute)
            {
                writer.WriteStartAttributeUtf8(utf8AttributeName, [], []);
                writer.WriteStringValue(discriminator);
                writer.WriteEndAttribute();
                return;
            }

            if (placement is XmlDiscriminatorPlacement.XsiType)
            {
                writer.WriteStartAttributeUtf8("type"u8, "xsi"u8, "http://www.w3.org/2001/XMLSchema-instance"u8);
                writer.WriteStringValue(discriminator);
                writer.WriteEndAttribute();
            }
        }

        #endregion

    }

}
