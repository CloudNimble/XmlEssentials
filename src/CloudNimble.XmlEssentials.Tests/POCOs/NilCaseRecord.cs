using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A record whose constructor parameters fill its members: <paramref name="Name"/> may be nil, and
    /// <paramref name="Code"/> and <paramref name="Note"/> are never nil.
    /// </summary>
    /// <param name="Name">The name, which a document must give and may give as nil.</param>
    /// <param name="Code">The code, which a document must give and never as nil.</param>
    /// <param name="Note">The note, which a document may leave out, having a default, and never gives as nil.</param>
    public sealed record NilCaseRecord(string? Name, [property: XmlElement(IsNullable = false)] string Code, [property: XmlElement(IsNullable = false)] string? Note = null);

}
