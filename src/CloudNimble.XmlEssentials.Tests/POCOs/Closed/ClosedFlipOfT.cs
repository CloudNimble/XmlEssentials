// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A derived type of <see cref="ClosedDuo{X, Y}"/> that passes its type parameters to it in the other order.
    /// </summary>
    /// <typeparam name="A">The second type argument of the duo.</typeparam>
    /// <typeparam name="B">The first type argument of the duo.</typeparam>
    public sealed class ClosedFlip<A, B> : ClosedDuo<B, A>
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value of the first type parameter, which is the second type argument of the duo.
        /// </summary>
        public A? First { get; set; }

        #endregion

    }

}
#endif
