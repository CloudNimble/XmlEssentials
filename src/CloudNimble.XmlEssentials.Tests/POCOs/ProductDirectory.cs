using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// Holds dictionaries whose values are of types with derived types, one for each discriminator placement and
    /// for each kind of dictionary a member can be declared as.
    /// </summary>
    public sealed class ProductDirectory
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets products whose derived type is written as a <c>kind</c> attribute, declared as the interface.
        /// </summary>
        public IDictionary<string, KindProduct?>? Kinds { get; set; }

        /// <summary>
        /// Gets or sets products whose derived type is named by the element, keyed by number.
        /// </summary>
        public SortedDictionary<int, Product?>? Numbered { get; set; }

        /// <summary>
        /// Gets or sets products whose derived type is named by the element.
        /// </summary>
        public Dictionary<string, Product?>? Products { get; set; }

        /// <summary>
        /// Gets or sets shapes of an abstract type, which every value must name the derived type of.
        /// </summary>
        public FrozenDictionary<string, KindShape>? Shapes { get; set; }

        /// <summary>
        /// Gets or sets products whose derived type is written as <c>xsi:type</c>, declared as the read-only interface.
        /// </summary>
        public IReadOnlyDictionary<string, XsiProduct>? Typed { get; set; }

        /// <summary>
        /// Gets or sets shapes declared as an interface, held as an immutable dictionary.
        /// </summary>
        public ImmutableDictionary<string, IKindShape>? Views { get; set; }

        #endregion

    }

}
