using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Finds the <see cref="ScalarKind"/> of a type, from its symbol or from the CLR name generated source gives it.
    /// </summary>
    /// <remarks>
    /// Each kind is declared once here, with the C# keyword and the full name a type of that kind is written
    /// with. The walker names a type by <see cref="SymbolHelpers.FullName"/>, and the XSD generator by the CLR name
    /// its table of built-in types gives, so both spellings lead to the same kind.
    /// </remarks>
    internal static class ScalarKinds
    {

        #region Fields

        /// <summary>
        /// Each kind with its C# keyword, or null for a type with none, and its fully qualified name.
        /// </summary>
        /// <remarks>
        /// Declared before <see cref="NameIndex"/>, which is built from it when the class is initialized.
        /// </remarks>
        private static readonly (ScalarKind Kind, string? Keyword, string FullName)[] Kinds =
        [
            (ScalarKind.String, "string", "global::System.String"),
            (ScalarKind.Boolean, "bool", "global::System.Boolean"),
            (ScalarKind.Byte, "byte", "global::System.Byte"),
            (ScalarKind.SByte, "sbyte", "global::System.SByte"),
            (ScalarKind.Int16, "short", "global::System.Int16"),
            (ScalarKind.UInt16, "ushort", "global::System.UInt16"),
            (ScalarKind.Int32, "int", "global::System.Int32"),
            (ScalarKind.UInt32, "uint", "global::System.UInt32"),
            (ScalarKind.Int64, "long", "global::System.Int64"),
            (ScalarKind.UInt64, "ulong", "global::System.UInt64"),
            (ScalarKind.Single, "float", "global::System.Single"),
            (ScalarKind.Double, "double", "global::System.Double"),
            (ScalarKind.Decimal, "decimal", "global::System.Decimal"),
            (ScalarKind.DateTime, null, WellKnownTypeNames.DateTime),
            (ScalarKind.DateTimeOffset, null, WellKnownTypeNames.DateTimeOffset),
            (ScalarKind.DateOnly, null, WellKnownTypeNames.DateOnly),
            (ScalarKind.TimeOnly, null, WellKnownTypeNames.TimeOnly),
            (ScalarKind.TimeSpan, null, WellKnownTypeNames.TimeSpan),
            (ScalarKind.Guid, null, WellKnownTypeNames.Guid),
        ];

        /// <summary>
        /// Each kind by every name a type of it is written with.
        /// </summary>
        private static readonly Dictionary<string, ScalarKind> NameIndex = CreateNameIndex();

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns whether a value of <paramref name="kind"/> is a value type, which a member that may be absent
        /// holds as its nullable form.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns><see langword="true"/> for every kind but <see cref="ScalarKind.None"/> and <see cref="ScalarKind.String"/>.</returns>
        internal static bool IsValueType(ScalarKind kind)
        {
            return kind is not (ScalarKind.None or ScalarKind.String);
        }

        /// <summary>
        /// Returns the kind of a type, from its symbol.
        /// </summary>
        /// <param name="type">The type. A nullable value type has no kind; its underlying type does.</param>
        /// <returns>The kind, or <see cref="ScalarKind.None"/>.</returns>
        internal static ScalarKind Of(ITypeSymbol type)
        {
            return type.SpecialType switch
            {
                SpecialType.System_String => ScalarKind.String,
                SpecialType.System_Boolean => ScalarKind.Boolean,
                SpecialType.System_Byte => ScalarKind.Byte,
                SpecialType.System_SByte => ScalarKind.SByte,
                SpecialType.System_Int16 => ScalarKind.Int16,
                SpecialType.System_UInt16 => ScalarKind.UInt16,
                SpecialType.System_Int32 => ScalarKind.Int32,
                SpecialType.System_UInt32 => ScalarKind.UInt32,
                SpecialType.System_Int64 => ScalarKind.Int64,
                SpecialType.System_UInt64 => ScalarKind.UInt64,
                SpecialType.System_Single => ScalarKind.Single,
                SpecialType.System_Double => ScalarKind.Double,
                SpecialType.System_Decimal => ScalarKind.Decimal,
                SpecialType.System_DateTime => ScalarKind.DateTime,
                SpecialType.None when type.TypeKind is not TypeKind.Enum && type.OriginalDefinition.SpecialType is not SpecialType.System_Nullable_T
                    => OfName(SymbolHelpers.FullName(type)),
                _ => ScalarKind.None,
            };
        }

        /// <summary>
        /// Returns the kind of a type, from the CLR name generated source gives it.
        /// </summary>
        /// <param name="clrTypeName">The name, without the <c>?</c> of a nullable value type (see <see cref="TypeRef"/>).</param>
        /// <returns>The kind, or <see cref="ScalarKind.None"/>.</returns>
        internal static ScalarKind OfName(string clrTypeName)
        {
            return NameIndex.TryGetValue(clrTypeName, out var kind) ? kind : ScalarKind.None;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Indexes <see cref="Kinds"/> by every name.
        /// </summary>
        /// <returns>The index.</returns>
        private static Dictionary<string, ScalarKind> CreateNameIndex()
        {
            var byName = new Dictionary<string, ScalarKind>(StringComparer.Ordinal);
            foreach (var (kind, keyword, fullName) in Kinds)
            {
                byName.Add(fullName, kind);
                if (keyword is not null)
                {
                    byName.Add(keyword, kind);
                }
            }

            return byName;
        }

        #endregion

    }

}
