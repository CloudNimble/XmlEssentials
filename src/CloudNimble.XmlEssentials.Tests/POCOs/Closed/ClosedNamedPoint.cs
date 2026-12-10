// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A value type that holds a reference, so it is not an unmanaged type.
    /// </summary>
    public struct ClosedNamedPoint
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the name of the point.
        /// </summary>
        public string? Name { get; set; }

        #endregion

    }

}
#endif
