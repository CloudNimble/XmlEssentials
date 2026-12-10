namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type with a member that is a pointer, which no document can hold.
    /// </summary>
    public sealed unsafe class PointerMember
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets an address.
        /// </summary>
        public int* Address { get; set; }

        #endregion

    }

}
