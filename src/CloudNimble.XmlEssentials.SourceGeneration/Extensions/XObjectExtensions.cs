using CloudNimble.XmlEssentials.SourceGeneration;
using Microsoft.CodeAnalysis;

namespace System.Xml.Linq
{

    /// <summary>
    /// Where a node of a schema document is in its file, for a diagnostic about it.
    /// </summary>
    internal static class SourceGeneration_XObjectExtensions
    {

        #region Public Methods

        /// <summary>
        /// Returns the location of the name of <paramref name="node"/> in the schema file it was read from.
        /// </summary>
        /// <param name="node">An element or an attribute of a schema document the parser read.</param>
        /// <returns>The location, in the file of the document that holds the node, which is an included file for a node of one.</returns>
        /// <exception cref="InvalidOperationException">
        /// The node is in no document, is in one the parser did not read from a file, or was read without its line
        /// information. Every diagnostic is reported before the node it is about is removed from its document.
        /// </exception>
        internal static Location GetLocation(this XObject node)
        {
            var document = node.Document
                ?? throw new InvalidOperationException("The schema node '" + node.ToString() + "' is in no document.");
            var source = document.Annotation<XsdSource>()
                ?? throw new InvalidOperationException("The schema node '" + node.ToString() + "' is in a document that was not read from a schema file.");
            return source.Locate(node);
        }

        #endregion

    }

}
