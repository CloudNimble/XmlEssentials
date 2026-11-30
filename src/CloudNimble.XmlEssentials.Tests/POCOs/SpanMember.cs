using System;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type with a member that is a ref struct, which cannot be held anywhere but on the stack.
    /// </summary>
    public sealed class SpanMember
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets a view of no memory.
        /// </summary>
        public Span<int> Window => default;

        #endregion

    }

}
