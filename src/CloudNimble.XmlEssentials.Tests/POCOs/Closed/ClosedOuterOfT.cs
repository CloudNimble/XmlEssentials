// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A generic type that holds a derived type of <see cref="ClosedDuo{X, Y}"/>, which takes its type parameter
    /// from this type.
    /// </summary>
    /// <typeparam name="T">The first type argument of the duo.</typeparam>
    public sealed class ClosedOuter<T>
    {

        /// <summary>
        /// A derived type of <see cref="ClosedDuo{X, Y}"/> with no type parameters of its own.
        /// </summary>
        public sealed class ClosedInner : ClosedDuo<T, short>
        {
        }

    }

}
#endif
