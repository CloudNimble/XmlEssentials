using System.Collections.Generic;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type derived from <see cref="ConvertedBase"/> that holds values declared as the base, as an item and as a member.
    /// </summary>
    public sealed class ConvertedDerived : ConvertedBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets values declared as the base, held as items of a collection with no wrapper.
        /// </summary>
        public List<ConvertedBase?> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets a value declared as the base, held as a member.
        /// </summary>
        public ConvertedBase? Single { get; set; }

        #endregion

    }

}
