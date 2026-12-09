// A closed type needs C# 15 and .NET 11, so this type exists only in the net11.0 build of the tests.
#if NET11_0_OR_GREATER
namespace CloudNimble.XmlEssentials.Tests.POCOs.Closed
{

    /// <summary>
    /// A derived type of <see cref="ClosedDuo{X, Y}"/> that passes its one type parameter as both type arguments.
    /// </summary>
    /// <typeparam name="T">Both type arguments of the duo.</typeparam>
    public sealed class ClosedTwin<T> : ClosedDuo<T, T>
    {
    }

}
#endif
