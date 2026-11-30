namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// What an independent reader reports for a fixture document.
    /// </summary>
    /// <param name="Elements">The number of start tags, empty elements included.</param>
    /// <param name="Attributes">The number of attributes, namespace declarations included.</param>
    /// <param name="Comments">The number of comments.</param>
    /// <param name="ProcessingInstructions">The number of processing instructions.</param>
    /// <param name="TextBytes">The UTF-8 length of all character data inside the root element.</param>
    /// <param name="NameDigest">SHA-256 over <c>{namespace}local</c> lines, one per element.</param>
    /// <param name="AttributeDigest">SHA-256 over <c>{namespace}local=value</c> lines, one per attribute.</param>
    /// <param name="TextDigest">SHA-256 over all character data inside the root element.</param>
    internal sealed record FixtureMetrics(int Elements, int Attributes, int Comments, int ProcessingInstructions, long TextBytes, string NameDigest, string AttributeDigest, string TextDigest);

}
