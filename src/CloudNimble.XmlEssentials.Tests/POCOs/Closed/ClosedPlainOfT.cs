// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A derived type of <see cref="ClosedDuo{X, Y}"/> whose first type argument must be an unmanaged type.
    /// </summary>
    /// <typeparam name="A">The first type argument of the duo.</typeparam>
    /// <typeparam name="B">The second type argument of the duo.</typeparam>
    public sealed class ClosedPlain<A, B> : ClosedDuo<A, B>
        where A : unmanaged
    {
    }

}
#endif
