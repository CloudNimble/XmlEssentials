using System.Collections.Generic;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// Holds types that inherit the namespace of their base type, and types that name it themselves, in every position
    /// that is not the document element: as a member, as the items of a wrapped collection, as an element chosen by its
    /// type, and as derived types written as <c>xsi:type</c> and as an element name.
    /// </summary>
    public sealed class InheritingRssFeedHolder
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets an element written under the element of its type.
        /// </summary>
        [XmlElement<InheritingRssFeed>]
        [XmlElement<ExplicitRssFeed>]
        public NamespacedRssBase? Chosen { get; set; }

        /// <summary>
        /// Gets or sets a member of a type that names its namespace itself.
        /// </summary>
        public ExplicitRssFeed? Explicit { get; set; }

        /// <summary>
        /// Gets or sets a member of a type that inherits its namespace.
        /// </summary>
        public InheritingRssFeed? Feed { get; set; }

        /// <summary>
        /// Gets or sets a wrapped collection of a type that inherits its namespace.
        /// </summary>
        [XmlArray]
        public List<InheritingRssFeed> Feeds { get; set; } = [];

        /// <summary>
        /// Gets or sets a member of a base type whose derived type is told apart by the name of its element.
        /// </summary>
        public ElementNamedRssBase? Named { get; set; }

        /// <summary>
        /// Gets or sets a member of a base type whose derived type is written as <c>xsi:type</c>.
        /// </summary>
        public PolyNamespacedBase? Poly { get; set; }

        #endregion

    }

}
