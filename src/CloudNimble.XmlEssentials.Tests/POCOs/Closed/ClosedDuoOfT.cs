// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A closed generic type of two type arguments, whose derived types pass their own type parameters to it in
    /// different orders and shapes.
    /// </summary>
    /// <typeparam name="X">The first type argument.</typeparam>
    /// <typeparam name="Y">The second type argument.</typeparam>
    public closed class ClosedDuo<X, Y>
    {
    }

}
#endif
