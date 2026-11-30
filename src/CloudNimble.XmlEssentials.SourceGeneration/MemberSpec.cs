namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// A serializable member of an object type.
    /// </summary>
    /// <param name="ClrName">The CLR member name.</param>
    /// <param name="Type">The type of the member.</param>
    /// <param name="LocalName">The XML local name.</param>
    /// <param name="NamespaceUri">The namespace URI, or empty.</param>
    /// <param name="IsAttribute">Whether the member is an XML attribute.</param>
    /// <param name="IsText">Whether the member is simple content.</param>
    /// <param name="IsCData">Whether simple content is written as CDATA.</param>
    /// <param name="IsCollection">Whether the member is a collection.</param>
    /// <param name="IsWrapped">Whether a collection is wrapped.</param>
    /// <param name="ItemLocalName">The item element local name for a collection.</param>
    /// <param name="ItemType">The type of each item of a collection, or <see cref="TypeRef.None"/>.</param>
    /// <param name="IsNillable">Whether a null value is nillable.</param>
    /// <param name="IsRequired">Whether the member is required.</param>
    /// <param name="CanSet">Whether the member can be assigned after construction.</param>
    /// <param name="IgnoreCondition">The ignore condition of the member.</param>
    /// <param name="Order">The explicit order, or null when the member sets none.</param>
    /// <param name="IsExtensionData">Whether the member is extension data.</param>
    /// <param name="IsMixed">Whether the member is mixed content.</param>
    /// <remarks>
    /// Its equality is the one the compiler generates for a record, over every property, which is what lets the
    /// generator skip a context whose members have not changed.
    /// </remarks>
    internal readonly record struct MemberSpec(
        string ClrName,
        TypeRef Type,
        string LocalName,
        string NamespaceUri,
        bool IsAttribute,
        bool IsText,
        bool IsCData,
        bool IsCollection,
        bool IsWrapped,
        string ItemLocalName,
        TypeRef ItemType,
        bool IsNillable,
        bool IsRequired,
        bool CanSet,
        MemberIgnoreCondition IgnoreCondition,
        int? Order,
        bool IsExtensionData,
        bool IsMixed)
    {

        #region Properties

        /// <summary>
        /// Gets the fully qualified CLR type name, as generated source writes it.
        /// </summary>
        internal string ClrTypeName => Type.ClrTypeName;

        /// <summary>
        /// Gets the name of the constructor parameter this member fills, or null.
        /// </summary>
        internal string? ConstructorParameter { get; init; }

        /// <summary>
        /// Gets the scalar kind of each item of a collection, or <see cref="ScalarKind.None"/>.
        /// </summary>
        internal ScalarKind ItemKind => ItemType.Kind;

        /// <summary>
        /// Gets the fully qualified item CLR type name for a collection, as generated source writes it.
        /// </summary>
        internal string ItemTypeName => ItemType.ClrTypeName;

        /// <summary>
        /// Gets the scalar kind of the member, or <see cref="ScalarKind.None"/> when it is written through its type info.
        /// </summary>
        internal ScalarKind Kind => Type.Kind;

        /// <summary>
        /// Gets whether the member's type can hold null and its element is never nil, because the <c>IsNullable</c> of
        /// <c>XmlElementAttribute</c> or <c>XmlArrayAttribute</c> is <see langword="false"/>, or because the schema does
        /// not declare the element nillable. A null is then left out when the member is written, or refused when the
        /// member is required.
        /// </summary>
        internal bool NeverNil { get; init; }

        /// <summary>
        /// Gets the fully qualified name of the type the runtime library names for the member when it refuses the null of
        /// an element that is never nil, set for a member that is <see cref="NeverNil"/> and is not a collection with no
        /// wrapper; otherwise null. A required member has no document for such a null, which may be neither absent nor
        /// nil, so the null is refused when it is written.
        /// </summary>
        internal string? NeverNilOwner { get; init; }

        /// <summary>
        /// Gets the fully qualified name of the type that declares the member, when the member is annotated as
        /// never reading null; otherwise null. A null it holds is refused when it is written under
        /// <c>RespectNullableAnnotations</c>.
        /// </summary>
        internal string? NullGetOwner { get; init; }

        /// <summary>
        /// Gets whether the member fills a constructor parameter that has no default value, which makes it required
        /// while <c>RespectRequiredConstructorParameters</c> is on.
        /// </summary>
        internal bool ParameterIsRequired { get; init; }

        /// <summary>
        /// Gets what a member generated from a schema needs beyond the rest, or null for any other member.
        /// </summary>
        internal XsdMemberDetails? Xsd { get; init; }

        #endregion

    }

}
