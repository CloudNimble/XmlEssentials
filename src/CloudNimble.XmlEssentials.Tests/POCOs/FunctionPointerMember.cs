namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type with a member that is a function pointer, which no document can hold.
    /// </summary>
    public sealed unsafe class FunctionPointerMember
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the code to call.
        /// </summary>
        public delegate*<int, void> Callback { get; set; }

        #endregion

    }

}
