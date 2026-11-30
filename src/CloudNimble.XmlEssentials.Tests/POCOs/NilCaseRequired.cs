namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that must be present and may be nil: <c>minOccurs="1"</c> and <c>nillable="true"</c>, which
    /// <see langword="required"/> alone says.
    /// </summary>
    public sealed class NilCaseRequired
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        public required string? Value { get; set; }

        #endregion

    }

}
