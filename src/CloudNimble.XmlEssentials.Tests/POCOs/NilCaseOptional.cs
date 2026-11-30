namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// An element that may be absent and may be nil: <c>minOccurs="0"</c> and <c>nillable="true"</c>, the default for a
    /// member whose type can hold null.
    /// </summary>
    public sealed class NilCaseOptional
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        public string? Value { get; set; }

        #endregion

    }

}
