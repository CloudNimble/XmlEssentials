using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The type of a member or of the items of a collection member: the type as it is declared, whether it is the
    /// nullable form of a value type, and its scalar kind.
    /// </summary>
    /// <param name="Name">
    /// The fully qualified name of the type, without the <c>?</c> of a nullable value type: <c>int</c> for both
    /// <c>int</c> and <c>int?</c>. Empty for no type.
    /// </param>
    /// <param name="IsNullableValueType">Whether the type is <see cref="System.Nullable{T}"/> of <paramref name="Name"/>.</param>
    /// <param name="Kind">The scalar kind of <paramref name="Name"/>, or <see cref="ScalarKind.None"/>.</param>
    /// <remarks>
    /// The facts are found once, where the type is first known: from the symbol in the walker (<see cref="Of"/>), and
    /// from the schema in the XSD generator (<see cref="FromName"/>). Nothing reads them back out of a name.
    /// </remarks>
    internal readonly record struct TypeRef(string Name, bool IsNullableValueType, ScalarKind Kind)
    {

        #region Fields

        /// <summary>
        /// No type: the item type of a member that is not a collection.
        /// </summary>
        internal static readonly TypeRef None = new("", false, ScalarKind.None);

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name generated source writes the type with: <see cref="Name"/>, followed by <c>?</c> for a
        /// nullable value type.
        /// </summary>
        internal string ClrTypeName => IsNullableValueType ? Name + "?" : Name;

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the type a schema maps a value to.
        /// </summary>
        /// <param name="name">The fully qualified name, or the C# keyword, of the type, without <c>?</c>.</param>
        /// <param name="isNullableValueType">Whether the member holds the nullable form of the value type.</param>
        /// <returns>The type, with the kind its name has.</returns>
        internal static TypeRef FromName(string name, bool isNullableValueType)
        {
            return new TypeRef(name, isNullableValueType, ScalarKinds.OfName(name));
        }

        /// <summary>
        /// Returns the type of a symbol.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>The type, with <see cref="System.Nullable{T}"/> unwrapped into <see cref="IsNullableValueType"/>.</returns>
        internal static TypeRef Of(ITypeSymbol type)
        {
            var underlying = SymbolHelpers.UnwrapNullable(type);
            return new TypeRef(SymbolHelpers.FullName(underlying), !ReferenceEquals(underlying, type), ScalarKinds.Of(underlying));
        }

        #endregion

    }

}
