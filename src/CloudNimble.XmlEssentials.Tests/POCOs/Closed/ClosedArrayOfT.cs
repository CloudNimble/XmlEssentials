// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A derived type of <see cref="ClosedDuo{X, Y}"/> whose type parameter is the second type argument, and the
    /// element type of an array that is the first.
    /// </summary>
    /// <typeparam name="T">The second type argument of the duo, and the element type of the first.</typeparam>
    public sealed class ClosedArray<T> : ClosedDuo<T[], T>
    {
    }

}
#endif
