namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The category of each band of <c>XMLESS</c> diagnostic ids. The thousands digit of an id is its band, and every
    /// descriptor in a band has that band's category, so one <c>.editorconfig</c> line can set the severity of a band.
    /// </summary>
    /// <remarks>
    /// The bands, their sub-bands, and the rule that ties a category to its band, are in
    /// <c>spec/29-diagnostic-ids.md</c>. A sub-band groups related rules inside a band and has no category of its own.
    /// Ids <c>XMLESS0000</c> to <c>XMLESS0099</c> are not used and have no category.
    /// </remarks>
    internal static class XmlDiagnosticCategories
    {

        #region Fields

        /// <summary>
        /// <c>XMLESS0100</c> to <c>XMLESS0999</c>: the context declaration, what it lists, and what the compilation must
        /// be for the generator to run.
        /// </summary>
        internal const string Context = "XmlEssentials.Context";

        /// <summary>
        /// <c>XMLESS5000</c> to <c>XMLESS5999</c>: converters, converter types, modifiers and callbacks.
        /// </summary>
        internal const string Converters = "XmlEssentials.Converters";

        /// <summary>
        /// <c>XMLESS7000</c> to <c>XMLESS7999</c>: a member that is obsolete or experimental.
        /// </summary>
        internal const string Lifecycle = "XmlEssentials.Lifecycle";

        /// <summary>
        /// <c>XMLESS2000</c> to <c>XMLESS2999</c>: how a member is mapped.
        /// </summary>
        internal const string MemberMapping = "XmlEssentials.MemberMapping";

        /// <summary>
        /// <c>XMLESS3000</c> to <c>XMLESS3999</c>: XML names, naming policies, <c>[XmlRoot]</c>, namespaces and prefixes.
        /// </summary>
        internal const string Naming = "XmlEssentials.Naming";

        /// <summary>
        /// <c>XMLESS4000</c> to <c>XMLESS4999</c>: derived types, discriminators, closed types and unions.
        /// </summary>
        internal const string Polymorphism = "XmlEssentials.Polymorphism";

        /// <summary>
        /// <c>XMLESS1000</c> to <c>XMLESS1999</c>: a type that cannot be serialized, constructors, and how an instance is
        /// created or populated.
        /// </summary>
        internal const string TypeShape = "XmlEssentials.TypeShape";

        /// <summary>
        /// <c>XMLESS6000</c> to <c>XMLESS6999</c>: a call to the library that is wrong, wasteful or unsafe.
        /// </summary>
        internal const string Usage = "XmlEssentials.Usage";

        /// <summary>
        /// <c>XMLESS8000</c> to <c>XMLESS8999</c>: a schema that is wrong: a file that cannot be read or resolved, or a
        /// schema that XML Schema does not allow.
        /// </summary>
        internal const string XsdInput = "XmlEssentials.XsdInput";

        /// <summary>
        /// <c>XMLESS9000</c> to <c>XMLESS9999</c>: a valid schema whose generated types are named, hold, read or write
        /// something other than what it describes.
        /// </summary>
        internal const string XsdOutput = "XmlEssentials.XsdOutput";

        #endregion

    }

}
