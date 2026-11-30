namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A self-referential type whose nested node is annotated as never null.
    /// </summary>
    public sealed class NonNullNode
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the nested node, which the annotation says is never null.
        /// </summary>
        public NonNullNode Child { get; set; } = null!;

        /// <summary>
        /// Gets or sets the label.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
