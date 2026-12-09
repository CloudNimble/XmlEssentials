// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A derived type of <see cref="ClosedDuo{X, Y}"/> that fixes its second type argument and is closed itself,
    /// so its own derived types stand in its place.
    /// </summary>
    /// <typeparam name="T">The first type argument of the duo.</typeparam>
    public closed class ClosedMid<T> : ClosedDuo<T, long>
    {
    }

}
#endif
