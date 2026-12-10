using System.Collections.Generic;
using System.Xml.Linq;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// What the schema reader keeps while it reads one set of schema files.
    /// </summary>
    /// <remarks>
    /// A schema file that another includes is a schema of its own as well, so its elements are read once and
    /// belong to both. They stay in the document of their own file, where their prefixes are declared, and the
    /// including schema lists them among its components.
    /// </remarks>
    internal sealed class XsdParseRun
    {

        #region Fields

        private readonly Dictionary<XElement, List<XElement>> _components = [];

        #endregion

        #region Properties

        /// <summary>
        /// Gets the elements whose named types have been checked. Each is checked, and reported, once, even when
        /// another file includes it.
        /// </summary>
        internal HashSet<XElement> TypesChecked { get; } = [];

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the top-level components of a schema document: the children of its document element, then
        /// those of the files it includes or imports, once they are merged.
        /// </summary>
        /// <param name="root">The <c>xs:schema</c> element of a document.</param>
        /// <returns>The components, a list that merging an include adds to.</returns>
        internal List<XElement> ComponentsOf(XElement root)
        {
            if (!_components.TryGetValue(root, out var components))
            {
                components = [.. root.Elements()];
                _components[root] = components;
            }

            return components;
        }

        #endregion

    }

}
