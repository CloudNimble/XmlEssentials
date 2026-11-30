using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The text of one schema file and where its lines start, which turns what the XML reader reports into a
    /// <see cref="Location"/> in that file.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The XML reader counts lines and positions from one, and ends a line at a carriage return, a line feed, or the
    /// two together (XML 1.0, 2.11). The offset of a position it reports is found from lines counted the same way, so
    /// it is the same character whatever line endings the file has. A next-line, line-separator or
    /// paragraph-separator character does not end a line in XML 1.0, and does not move the offset.
    /// </para>
    /// <para>
    /// The line and character of a location are those of its offset in <see cref="SourceText"/>, which is how the
    /// compiler and an editor count lines; they also end a line at those three characters. The parser keeps one
    /// source with the document it reads from the file, as an annotation; nothing of it flows into a pipeline value.
    /// </para>
    /// </remarks>
    internal sealed class XsdSource
    {

        #region Fields

        /// <summary>
        /// The characters that end a name in markup: white space, the equals sign of an attribute, and the end of a
        /// tag (XML 1.0, 2.3 and 3.1).
        /// </summary>
        private static readonly char[] NameEnds = [' ', '\t', '\r', '\n', '=', '/', '>'];

        /// <summary>
        /// The offset of the first character of each line as the XML reader counts lines, the first line first.
        /// </summary>
        private readonly int[] _lineStarts;

        /// <summary>
        /// The text as the compiler and an editor see it, which gives a location its line and character.
        /// </summary>
        private readonly SourceText _text;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the path of the schema file, as the compilation names the AdditionalFile.
        /// </summary>
        internal string Path { get; }

        /// <summary>
        /// Gets an empty location at the start of the file.
        /// </summary>
        internal Location Start => Span(0, 0);

        /// <summary>
        /// Gets the text of the schema file.
        /// </summary>
        internal string Text { get; }

        #endregion

        #region Constructors

        /// <summary>
        /// Creates the source of a schema file.
        /// </summary>
        /// <param name="path">The path of the AdditionalFile.</param>
        /// <param name="text">The text of the file, or an empty string when it could not be read.</param>
        internal XsdSource(string path, string text)
        {
            Path = path;
            Text = text;
            var starts = new List<int> { 0 };
            for (var index = 0; index < text.Length; index++)
            {
                if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    // A carriage return and a line feed end one line.
                    index++;
                }

                if (text[index] is '\r' or '\n')
                {
                    starts.Add(index + 1);
                }
            }

            _lineStarts = [.. starts];
            _text = SourceText.From(text);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the location of the name of an element or an attribute of the document read from this file.
        /// </summary>
        /// <param name="node">An element or an attribute that was read with its line information.</param>
        /// <returns>The location, spanning the name as the file writes it, prefix included.</returns>
        /// <exception cref="InvalidOperationException">The node has no line information.</exception>
        internal Location Locate(XObject node)
        {
            var info = (IXmlLineInfo)node;
            if (!info.HasLineInfo())
            {
                throw new InvalidOperationException("The schema node '" + node.ToString() + "' was read without its line information.");
            }

            return LocateName(Offset(info.LineNumber, info.LinePosition));
        }

        /// <summary>
        /// Returns the location an <see cref="XmlException"/> reports, or the start of the file when it reports none.
        /// </summary>
        /// <param name="exception">The exception the reader threw.</param>
        /// <returns>An empty location at the line and position of the exception.</returns>
        /// <remarks>
        /// The reader reports line zero when it has read nothing, as for an empty file. The position may be one past
        /// the last character, where the file ends too soon.
        /// </remarks>
        internal Location Locate(XmlException exception)
        {
            return exception.LineNumber > 0 ? Span(Offset(exception.LineNumber, exception.LinePosition), 0) : Start;
        }

        /// <summary>
        /// Returns the location of the name that starts at <paramref name="offset"/>.
        /// </summary>
        /// <param name="offset">The offset of the first character of a name in markup.</param>
        /// <returns>The location, spanning the name up to the first character that ends it.</returns>
        /// <remarks>
        /// The name is markup the reader has read, or the keyword of a declaration, so a character that ends it
        /// follows it in the text.
        /// </remarks>
        internal Location LocateName(int offset)
        {
            // A declaration keyword may be the last thing in a file that is being typed.
            var end = Text.IndexOfAny(NameEnds, offset);
            return Span(offset, (end < 0 ? Text.Length : end) - offset);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the offset of a line and a position as the XML reader counts them.
        /// </summary>
        /// <param name="lineNumber">The line, from one.</param>
        /// <param name="linePosition">The position on the line, from one.</param>
        /// <returns>The offset in the text.</returns>
        private int Offset(int lineNumber, int linePosition)
        {
            return _lineStarts[lineNumber - 1] + linePosition - 1;
        }

        /// <summary>
        /// Creates the location of characters that are on one line.
        /// </summary>
        /// <param name="offset">The offset of the first character.</param>
        /// <param name="length">The number of characters.</param>
        /// <returns>The location, with the zero-based line and character of the offset.</returns>
        private Location Span(int offset, int length)
        {
            var span = new TextSpan(offset, length);
            return Location.Create(Path, span, _text.Lines.GetLinePositionSpan(span));
        }

        #endregion

    }

}
