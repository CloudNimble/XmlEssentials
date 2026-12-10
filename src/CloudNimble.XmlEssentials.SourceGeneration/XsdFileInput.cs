namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// One <c>*.xsd</c> AdditionalFile, with optional MSBuild metadata.
    /// </summary>
    /// <param name="Path">The AdditionalFile path.</param>
    /// <param name="Text">The schema text, or null when the file could not be read.</param>
    /// <param name="NamespaceName">The C# namespace, or empty to use the compilation default.</param>
    /// <param name="ContextName">The context type name, or empty to derive it from the file name.</param>
    internal readonly record struct XsdFileInput(string Path, string? Text, string NamespaceName, string ContextName);

}
