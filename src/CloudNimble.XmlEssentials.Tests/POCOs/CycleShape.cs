using System.Collections.Generic;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A polymorphic shape, identified by a <c>kind</c> attribute, that can hold other shapes and itself.
    /// </summary>
    [XmlPolymorphic(TypeDiscriminatorPropertyName = "kind", DiscriminatorPlacement = XmlDiscriminatorPlacement.Attribute)]
    [XmlDerivedType<CycleCircle>("circle")]
    public abstract class CycleShape
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a shape held as a member.
        /// </summary>
        public CycleShape? Back { get; set; }

        /// <summary>
        /// Gets or sets shapes held as items of a collection with no wrapper.
        /// </summary>
        public List<CycleShape?> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Label { get; set; }

        #endregion

    }

}
