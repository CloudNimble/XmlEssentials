using System;
using System.Collections.Generic;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The built-in types of XML Schema, by local name, with the CLR type a member of each is generated as.
    /// </summary>
    /// <remarks>
    /// The names are those XML Schema Part 2 defines, in 3.2 and 3.3, and the 1.1 additions
    /// (<c>anyAtomicType</c>, <c>dateTimeStamp</c>, <c>yearMonthDuration</c>, <c>dayTimeDuration</c>). A name that is
    /// not here is no type of XML Schema, and is reported where the schema names it. The mapping runs one way:
    /// many names map to <c>string</c>, so it has no inverse.
    /// </remarks>
    internal static class XsdBuiltInTypes
    {

        #region Fields

        /// <summary>
        /// The CLR type of each built-in type, by its local name.
        /// </summary>
        private static readonly Dictionary<string, string> ClrTypes = new(StringComparer.Ordinal)
        {
            ["boolean"] = "bool",
            ["byte"] = "sbyte",
            ["unsignedByte"] = "byte",
            ["short"] = "short",
            ["unsignedShort"] = "ushort",
            ["int"] = "int",
            ["integer"] = "int",
            ["unsignedInt"] = "uint",
            ["long"] = "long",
            ["unsignedLong"] = "ulong",
            ["float"] = "float",
            ["double"] = "double",
            ["decimal"] = "decimal",
            ["dateTime"] = WellKnownTypeNames.DateTime,
            ["date"] = WellKnownTypeNames.DateOnly,
            ["time"] = WellKnownTypeNames.TimeOnly,
            ["duration"] = WellKnownTypeNames.TimeSpan,
            ["base64Binary"] = WellKnownTypeNames.ByteArrayKeyword,
            ["anyURI"] = WellKnownTypeNames.Uri,
            ["string"] = "string",
            ["normalizedString"] = "string",
            ["token"] = "string",
            ["language"] = "string",
            ["Name"] = "string",
            ["NCName"] = "string",
            ["ID"] = "string",
            ["IDREF"] = "string",
            ["IDREFS"] = "string",
            ["ENTITY"] = "string",
            ["ENTITIES"] = "string",
            ["NMTOKEN"] = "string",
            ["NMTOKENS"] = "string",
            ["NOTATION"] = "string",
            ["QName"] = "string",
            ["hexBinary"] = "string",
            ["gYear"] = "string",
            ["gMonth"] = "string",
            ["gDay"] = "string",
            ["gYearMonth"] = "string",
            ["gMonthDay"] = "string",
            ["nonNegativeInteger"] = "string",
            ["positiveInteger"] = "string",
            ["negativeInteger"] = "string",
            ["nonPositiveInteger"] = "string",
            ["anySimpleType"] = "string",
            ["anyAtomicType"] = "string",
            ["anyType"] = "string",
            ["dateTimeStamp"] = "string",
            ["yearMonthDuration"] = "string",
            ["dayTimeDuration"] = "string",
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the CLR type of a built-in type of XML Schema.
        /// </summary>
        /// <param name="localName">The local name of the type.</param>
        /// <returns>The CLR type name as generated source writes it, or null for a name XML Schema does not define.</returns>
        internal static string? ClrTypeOf(string localName)
        {
            return ClrTypes.TryGetValue(localName, out var clrType) ? clrType : null;
        }

        #endregion

    }

}
