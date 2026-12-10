using System.Collections.Generic;
using System.Text;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Builds generated code as a list of lines, with the calls of <see cref="StringBuilder"/> that build it as text.
    /// </summary>
    /// <remarks>
    /// Code built before the emitter knows where it goes is kept as lines, without line breaks and starting at column
    /// 0 of the block it belongs in, so the emitter writes each line once at the indent of that block and never splits
    /// or rewrites text.
    /// </remarks>
    internal sealed class CodeLines
    {

        #region Fields

        /// <summary>
        /// The line being built.
        /// </summary>
        private readonly StringBuilder _current = new();

        /// <summary>
        /// The lines that are finished.
        /// </summary>
        private readonly List<string> _lines = [];

        #endregion

        #region Properties

        /// <summary>
        /// Gets the number of finished lines.
        /// </summary>
        internal int Count => _lines.Count;

        #endregion

        #region Public Methods

        /// <summary>
        /// Appends text to the line being built.
        /// </summary>
        /// <param name="text">The text, with no line break.</param>
        /// <returns>This instance.</returns>
        internal CodeLines Append(string text)
        {
            _current.Append(text);
            return this;
        }

        /// <summary>
        /// Appends a character to the line being built.
        /// </summary>
        /// <param name="character">The character, which is not a line break.</param>
        /// <returns>This instance.</returns>
        internal CodeLines Append(char character)
        {
            _current.Append(character);
            return this;
        }

        /// <summary>
        /// Appends a number to the line being built, as <see cref="StringBuilder.Append(int)"/> writes it.
        /// </summary>
        /// <param name="value">The number.</param>
        /// <returns>This instance.</returns>
        internal CodeLines Append(int value)
        {
            _current.Append(value);
            return this;
        }

        /// <summary>
        /// Appends text built elsewhere to the line being built.
        /// </summary>
        /// <param name="text">The text, with no line break.</param>
        /// <returns>This instance.</returns>
        internal CodeLines Append(StringBuilder text)
        {
            _current.Append(text);
            return this;
        }

        /// <summary>
        /// Finishes the line being built.
        /// </summary>
        /// <returns>This instance.</returns>
        internal CodeLines AppendLine()
        {
            _lines.Add(_current.ToString());
            _current.Clear();
            return this;
        }

        /// <summary>
        /// Appends text to the line being built and finishes it.
        /// </summary>
        /// <param name="text">The text, with no line break.</param>
        /// <returns>This instance.</returns>
        internal CodeLines AppendLine(string text)
        {
            _current.Append(text);
            return AppendLine();
        }

        /// <summary>
        /// Returns the finished lines.
        /// </summary>
        /// <returns>The lines, in order.</returns>
        internal EquatableArray<string> ToLines()
        {
            return new EquatableArray<string>(_lines.ToArray());
        }

        #endregion

    }

}
