namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// What a member generated from a schema needs beyond what a member of a hand-written type has.
    /// </summary>
    /// <remarks>
    /// The parser fills the details in as it reads the member, so the properties can be set. Two details are equal
    /// when every property is, the elements of <see cref="Choices"/> in order.
    /// </remarks>
    internal sealed record XsdMemberDetails
    {

        #region Properties

        /// <summary>
        /// Gets or sets the elements the member may hold, each standing for a type, or <see langword="null"/> when
        /// the member is one element.
        /// </summary>
        internal EquatableArray<XsdAlternative>? Choices { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member is named by the generator and not by the schema,
        /// as the member of a choice is. Its name gives way to the names the schema gives.
        /// </summary>
        internal bool HasGeneratedName { get; set; }

        /// <summary>
        /// Gets or sets the C# expression the property starts with, or an empty string for none.
        /// </summary>
        internal string Initializer { get; set; } = "";

        /// <summary>
        /// Gets or sets a value indicating whether the member's element is in no namespace although the schema
        /// has a target namespace.
        /// </summary>
        internal bool IsUnqualified { get; set; }

        /// <summary>
        /// Gets or sets the namespace of the items of a wrapped collection: a URI, an empty string for no
        /// namespace, or <see langword="null"/> when they take the default namespace in scope.
        /// </summary>
        internal string? ItemNamespace { get; set; }

        #endregion

    }

}
