using System.Globalization;
using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// One message of a schema diagnostic whose message varies, with the diagnostic it is reported as.
    /// </summary>
    /// <remarks>
    /// A descriptor whose format is <c>{0}</c> takes its whole message from one of these. The templates are fields of
    /// <see cref="XsdMessages"/>, so that every message a schema diagnostic can have is written in one place and is held
    /// to the rule for messages in <c>spec/29-diagnostic-ids.md</c>.
    /// </remarks>
    internal sealed class XsdMessage
    {

        #region Properties

        /// <summary>
        /// Gets the diagnostic the message is reported as.
        /// </summary>
        internal DiagnosticDescriptor Descriptor { get; }

        /// <summary>
        /// Gets the composite format of the message.
        /// </summary>
        internal string Template { get; }

        #endregion

        #region Constructors

        /// <summary>
        /// Creates a message.
        /// </summary>
        /// <param name="descriptor">The diagnostic the message is reported as, whose format is <c>{0}</c>.</param>
        /// <param name="template">The composite format of the message.</param>
        internal XsdMessage(DiagnosticDescriptor descriptor, string template)
        {
            Descriptor = descriptor;
            Template = template;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Creates the diagnostic with this message.
        /// </summary>
        /// <param name="location">Where the diagnostic is.</param>
        /// <param name="arguments">The arguments of the template.</param>
        /// <returns>The diagnostic.</returns>
        internal Diagnostic Create(Location location, params object[] arguments)
        {
            return Diagnostic.Create(Descriptor, location, Text(arguments));
        }

        /// <summary>
        /// Returns the message with its arguments.
        /// </summary>
        /// <param name="arguments">The arguments of the template.</param>
        /// <returns>The message.</returns>
        internal string Text(params object[] arguments)
        {
            return string.Format(CultureInfo.InvariantCulture, Template, arguments);
        }

        #endregion

    }

}
