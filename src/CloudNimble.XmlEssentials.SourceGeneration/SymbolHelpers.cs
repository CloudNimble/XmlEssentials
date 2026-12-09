using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Attribute and type helpers for the generator.
    /// </summary>
    internal static class SymbolHelpers
    {

        #region Fields

        // The metadata names of the types the generator knows, which KnownSymbols resolves. A generic type is named
        // with its arity, as GetTypeByMetadataName takes it.

        /// <summary>
        /// The metadata name of <c>[AllowNull]</c>, a nullable-state attribute that lets a member be set to null.
        /// </summary>
        internal const string AllowNullAttribute = "System.Diagnostics.CodeAnalysis.AllowNullAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlArray]</c>, which wraps the items of a collection member in one element.
        /// </summary>
        internal const string ArrayAttribute = "CloudNimble.Text.Xml.Serialization.XmlArrayAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlArrayItem]</c>, which names the item elements of a collection member.
        /// </summary>
        internal const string ArrayItemAttribute = "CloudNimble.Text.Xml.Serialization.XmlArrayItemAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlArrayItem&lt;T&gt;]</c>, which names the item element for one item type of a
        /// collection member.
        /// </summary>
        internal const string ArrayItemAttributeOfT = "CloudNimble.Text.Xml.Serialization.XmlArrayItemAttribute`1";

        /// <summary>
        /// The metadata name of <c>[XmlAttribute]</c>, which maps a member to an XML attribute.
        /// </summary>
        internal const string AttributeAttribute = "CloudNimble.Text.Xml.Serialization.XmlAttributeAttribute";

        /// <summary>
        /// The metadata name of the BCL's <c>System.Xml.Serialization.XmlIncludeAttribute</c>, which XMLESS4000
        /// reports in the consumer's type graph. The generator only compares symbols with it.
        /// </summary>
        internal const string BclXmlInclude = "System.Xml.Serialization.XmlIncludeAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlCData]</c>, which writes a member's text as a CDATA section.
        /// </summary>
        internal const string CDataAttribute = "CloudNimble.Text.Xml.Serialization.XmlCDataAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlConstructor]</c>, which marks the constructor a type is created with.
        /// </summary>
        internal const string ConstructorAttribute = "CloudNimble.Text.Xml.Serialization.XmlConstructorAttribute";

        /// <summary>
        /// The metadata name of <c>XmlSerializerContext</c>, the base class of every generated context.
        /// </summary>
        internal const string ContextType = "CloudNimble.Text.Xml.Serialization.XmlSerializerContext";

        /// <summary>
        /// The metadata name of <c>[XmlConverter]</c>, which gives a type or a member a converter of its own.
        /// </summary>
        internal const string ConverterAttribute = "CloudNimble.Text.Xml.Serialization.XmlConverterAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlDerivedType]</c>, which declares a derived type of a polymorphic type.
        /// </summary>
        internal const string DerivedTypeAttribute = "CloudNimble.Text.Xml.Serialization.XmlDerivedTypeAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlDerivedType&lt;T&gt;]</c>, the generic form of <see cref="DerivedTypeAttribute"/>.
        /// </summary>
        internal const string DerivedTypeAttributeOfT = "CloudNimble.Text.Xml.Serialization.XmlDerivedTypeAttribute`1";

        /// <summary>
        /// The metadata name of <c>IDictionary&lt;TKey, TValue&gt;</c>, which makes a type a dictionary.
        /// </summary>
        internal const string DictionaryInterface = "System.Collections.Generic.IDictionary`2";

        /// <summary>
        /// The metadata name of <c>[DisallowNull]</c>, a nullable-state attribute that refuses a null set on a member.
        /// </summary>
        internal const string DisallowNullAttribute = "System.Diagnostics.CodeAnalysis.DisallowNullAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlElement]</c>, which maps a member to an XML element.
        /// </summary>
        internal const string ElementAttribute = "CloudNimble.Text.Xml.Serialization.XmlElementAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlElement&lt;T&gt;]</c>, which names the element for one type a member may hold.
        /// </summary>
        internal const string ElementAttributeOfT = "CloudNimble.Text.Xml.Serialization.XmlElementAttribute`1";

        /// <summary>
        /// The metadata name of <c>[XmlExtensionData]</c>, which keeps the elements and attributes no member reads.
        /// </summary>
        internal const string ExtensionDataAttribute = "CloudNimble.Text.Xml.Serialization.XmlExtensionDataAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlIgnore]</c>, which leaves a member out always or under a condition.
        /// </summary>
        internal const string IgnoreAttribute = "CloudNimble.Text.Xml.Serialization.XmlIgnoreAttribute";

        /// <summary>
        /// The metadata name of the library's <c>[XmlInclude]</c>, which includes a member that is not public, and
        /// which XMLESS4000 reports when it is put on a type.
        /// </summary>
        internal const string IncludeAttribute = "CloudNimble.Text.Xml.Serialization.XmlIncludeAttribute";

        /// <summary>
        /// The metadata name of <c>KeyValuePair&lt;TKey, TValue&gt;</c>, the item type of a dictionary.
        /// </summary>
        internal const string KeyValuePair = "System.Collections.Generic.KeyValuePair`2";

        /// <summary>
        /// The metadata name of <c>[MaybeNull]</c>, a nullable-state attribute that lets a member's getter return null.
        /// </summary>
        internal const string MaybeNullAttribute = "System.Diagnostics.CodeAnalysis.MaybeNullAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlMixed]</c>, which marks the member that holds mixed content.
        /// </summary>
        internal const string MixedAttribute = "CloudNimble.Text.Xml.Serialization.XmlMixedAttribute";

        /// <summary>
        /// The metadata name of <c>XmlMixedContentItem</c>, the item of the collection that holds mixed content.
        /// </summary>
        internal const string MixedContentItem = "CloudNimble.Text.Xml.Serialization.XmlMixedContentItem";

        /// <summary>
        /// The metadata name of <c>XmlMixedText</c>, the item that holds a run of text in mixed content.
        /// </summary>
        internal const string MixedText = "CloudNimble.Text.Xml.Serialization.XmlMixedText";

        /// <summary>
        /// The metadata name of <c>[NotNull]</c>, a nullable-state attribute that says a member's getter never returns null.
        /// </summary>
        internal const string NotNullAttribute = "System.Diagnostics.CodeAnalysis.NotNullAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlPolymorphic]</c>, which says how the derived types of a type are written.
        /// </summary>
        internal const string PolymorphicAttribute = "CloudNimble.Text.Xml.Serialization.XmlPolymorphicAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlPropertyName]</c>, which gives a member its XML name.
        /// </summary>
        internal const string PropertyNameAttribute = "CloudNimble.Text.Xml.Serialization.XmlPropertyNameAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlPropertyOrder]</c>, which gives a member its place in the write order.
        /// </summary>
        internal const string PropertyOrderAttribute = "CloudNimble.Text.Xml.Serialization.XmlPropertyOrderAttribute";

        /// <summary>
        /// The metadata name of <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>, which makes a type a dictionary.
        /// </summary>
        internal const string ReadOnlyDictionaryInterface = "System.Collections.Generic.IReadOnlyDictionary`2";

        /// <summary>
        /// The metadata name of <c>[XmlRequired]</c>, which makes a member required when it is read.
        /// </summary>
        internal const string RequiredAttribute = "CloudNimble.Text.Xml.Serialization.XmlRequiredAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlRoot]</c>, which names the document element of a type.
        /// </summary>
        internal const string RootAttribute = "CloudNimble.Text.Xml.Serialization.XmlRootAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlSerializable&lt;T&gt;]</c>, which lists a type on a context and which the
        /// generator's attribute provider looks for.
        /// </summary>
        internal const string SerializableAttributeMetadataName = "CloudNimble.Text.Xml.Serialization.XmlSerializableAttribute`1";

        /// <summary>
        /// The metadata name of <c>XmlSerializerOptions</c>, the second parameter of an intercepted call.
        /// </summary>
        internal const string SerializerOptionsType = "CloudNimble.Text.Xml.XmlSerializerOptions";

        /// <summary>
        /// The metadata name of <c>XmlSerializer</c>, whose calls are intercepted.
        /// </summary>
        internal const string SerializerType = "CloudNimble.Text.Xml.XmlSerializer";

        /// <summary>
        /// The metadata name of <c>[XmlSourceGenerationOptions]</c>, the options seed of a context.
        /// </summary>
        internal const string SourceGenerationOptionsAttribute = "CloudNimble.Text.Xml.Serialization.XmlSourceGenerationOptionsAttribute";

        /// <summary>
        /// The metadata name of <c>[XmlText]</c>, which maps a member to the text of its element.
        /// </summary>
        internal const string TextAttribute = "CloudNimble.Text.Xml.Serialization.XmlTextAttribute";

        /// <summary>
        /// The metadata name of <c>XmlDocument</c>, the library's DOM document, which is read and written as XML.
        /// </summary>
        internal const string XmlDocumentType = "CloudNimble.Text.Xml.XmlDocument";

        /// <summary>
        /// The metadata name of <c>XmlElementNode</c>, a node of the library's DOM, which is read and written as XML.
        /// </summary>
        internal const string XmlElementNodeType = "CloudNimble.Text.Xml.Nodes.XmlElementNode";

        /// <summary>
        /// The metadata name of <c>XmlElement</c>, an element of the library's DOM, which is read and written as XML.
        /// </summary>
        internal const string XmlElementType = "CloudNimble.Text.Xml.XmlElement";

        /// <summary>
        /// The metadata name of <c>XmlNode</c>, the base node of the library's DOM, which is read and written as XML.
        /// </summary>
        internal const string XmlNodeType = "CloudNimble.Text.Xml.Nodes.XmlNode";

        /// <summary>
        /// The types with no <see cref="ScalarKind"/> that the runtime library still reads and writes as one text value.
        /// </summary>
        private static readonly HashSet<string> TextValueTypeNames = new(System.StringComparer.Ordinal)
        {
            WellKnownTypeNames.BigInteger,
            WellKnownTypeNames.ByteArray,
            WellKnownTypeNames.Half,
            WellKnownTypeNames.Int128,
            WellKnownTypeNames.MemoryOfByte,
            WellKnownTypeNames.ReadOnlyMemoryOfByte,
            WellKnownTypeNames.UInt128,
            WellKnownTypeNames.Uri,
            WellKnownTypeNames.Version,
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns whether <paramref name="data"/> is an instance of <paramref name="attributeType"/> or of a type derived from it.
        /// </summary>
        /// <param name="data">The attribute.</param>
        /// <param name="attributeType">The attribute type, from <see cref="KnownSymbols"/>; null when the compilation does not have it.</param>
        /// <returns><see langword="true"/> when the attribute matches; never when <paramref name="attributeType"/> is null.</returns>
        /// <remarks>
        /// <see cref="AttributeData.AttributeClass"/> is documented as null when the attribute type cannot be found,
        /// and such an attribute is not one of the library's. A generic attribute matches its definition.
        /// </remarks>
        internal static bool Is(AttributeData data, INamedTypeSymbol? attributeType)
        {
            for (var type = data.AttributeClass; type is not null; type = type.BaseType)
            {
                if (KnownSymbols.IsDefinition(type, attributeType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the first attribute of type <paramref name="attributeType"/> on <paramref name="symbol"/>.
        /// </summary>
        /// <param name="symbol">The symbol.</param>
        /// <param name="attributeType">The attribute type, from <see cref="KnownSymbols"/>, or null.</param>
        /// <returns>The attribute, or null.</returns>
        internal static AttributeData? GetAttribute(ISymbol symbol, INamedTypeSymbol? attributeType)
        {
            foreach (var attribute in symbol.GetAttributes())
            {
                if (Is(attribute, attributeType))
                {
                    return attribute;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns every attribute of type <paramref name="attributeType"/> on <paramref name="symbol"/>.
        /// </summary>
        /// <param name="symbol">The symbol.</param>
        /// <param name="attributeType">The attribute type, from <see cref="KnownSymbols"/>, or null.</param>
        /// <returns>The attributes.</returns>
        internal static List<AttributeData> GetAttributes(ISymbol symbol, INamedTypeSymbol? attributeType)
        {
            var list = new List<AttributeData>();
            foreach (var attribute in symbol.GetAttributes())
            {
                if (Is(attribute, attributeType))
                {
                    list.Add(attribute);
                }
            }

            return list;
        }

        /// <summary>
        /// Returns a named or constructor argument as a string.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="name">The argument name.</param>
        /// <returns>The string, or null.</returns>
        internal static string? GetString(AttributeData attribute, string name)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key == name && argument.Value.Value is string text)
                {
                    return text;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns a named argument as an int, or <paramref name="fallback"/>.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="name">The argument name.</param>
        /// <param name="fallback">The value when the argument is absent.</param>
        /// <returns>The integer.</returns>
        internal static int GetInt(AttributeData attribute, string name, int fallback)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                // An enumeration is given as its underlying type, which is a byte for several of the option enumerations.
                if (argument.Key == name && argument.Value.Value is int or byte or sbyte or short or ushort)
                {
                    return System.Convert.ToInt32(argument.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            return fallback;
        }

        /// <summary>
        /// Returns a named argument as a bool, or null when the attribute does not set it.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="name">The name of the argument.</param>
        /// <returns>The value, or null.</returns>
        internal static bool? GetNullableBool(AttributeData attribute, string name)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key == name && argument.Value.Value is bool value)
                {
                    return value;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns a named argument as an int, or null when the attribute does not set it.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="name">The name of the argument.</param>
        /// <returns>The value, or null.</returns>
        internal static int? GetNullableInt(AttributeData attribute, string name)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key == name && argument.Value.Value is int value)
                {
                    return value;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the ignore condition the <c>[XmlIgnore]</c> of <paramref name="member"/> gives.
        /// </summary>
        /// <param name="member">The property or field.</param>
        /// <param name="type">The type of the member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see cref="MemberIgnoreCondition.FromOptions"/> when the member has no <c>[XmlIgnore]</c>; otherwise its
        /// condition, <see cref="MemberIgnoreCondition.Always"/> when it names none.
        /// <see cref="MemberIgnoreCondition.WhenWritingNullReference"/> is resolved for the type: a null reference is
        /// left out (<see cref="MemberIgnoreCondition.WhenWritingNull"/>), and a nullable value with no value is not
        /// (<see cref="MemberIgnoreCondition.Never"/>).
        /// </returns>
        internal static MemberIgnoreCondition IgnoreCondition(ISymbol member, ITypeSymbol? type, KnownSymbols known)
        {
            if (GetAttribute(member, known.IgnoreAttribute) is not { } ignore)
            {
                return MemberIgnoreCondition.FromOptions;
            }

            var condition = (MemberIgnoreCondition)GetInt(ignore, AttributeArgumentNames.Condition, (int)MemberIgnoreCondition.Always);
            return condition is MemberIgnoreCondition.WhenWritingNullReference
                ? type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } ? MemberIgnoreCondition.Never : MemberIgnoreCondition.WhenWritingNull
                : condition;
        }

        /// <summary>
        /// Returns the type of a property or field that the binder takes as a member, before it looks at its
        /// <c>[XmlIgnore]</c>.
        /// </summary>
        /// <param name="member">A member of a type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// The type of an instance property with a getter and no parameters, or of an instance field that is not a
        /// constant, when its getter or the field is public or it is marked <c>[XmlInclude]</c>; otherwise
        /// <see langword="null"/>.
        /// </returns>
        /// <remarks>
        /// These are the rules <c>XmlObjectBinder.TryCreateModel</c> turns a member away by before anything else, and
        /// <see cref="TypeGraphWalker.TryBindMember"/> by before it binds one. A field is taken only when the options
        /// include fields, which an analyzer does not know, so every field is taken here.
        /// </remarks>
        internal static ITypeSymbol? CandidateMemberType(ISymbol member, KnownSymbols known)
        {
            ITypeSymbol type;
            bool isPublic;
            switch (member)
            {
                case IPropertySymbol { IsStatic: false, Parameters.Length: 0, GetMethod: { } getter } property:
                    type = property.Type;
                    isPublic = getter.DeclaredAccessibility is Accessibility.Public;
                    break;
                case IFieldSymbol { IsStatic: false, IsConst: false } field:
                    type = field.Type;
                    isPublic = field.DeclaredAccessibility is Accessibility.Public;
                    break;
                default:
                    return null;
            }

            return isPublic || GetAttribute(member, known.IncludeAttribute) is not null ? type : null;
        }

        /// <summary>
        /// Returns whether the binder maps a property or field: whether it is a member at all, and is not
        /// <c>[XmlIgnore]</c> with <c>Always</c>.
        /// </summary>
        /// <param name="member">A member of a type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> for a member <see cref="CandidateMemberType"/> takes whose ignore condition is not
        /// <see cref="MemberIgnoreCondition.Always"/>; a bare <c>[XmlIgnore]</c> is <c>Always</c>.
        /// </returns>
        /// <remarks>
        /// Nothing else the binder does with a member, its placements among them, happens to one it does not map, so the
        /// analyzers say nothing about those of one but that they have no effect.
        /// </remarks>
        internal static bool IsMapped(ISymbol member, KnownSymbols known)
        {
            return CandidateMemberType(member, known) is { } type && IgnoreCondition(member, type, known) is not MemberIgnoreCondition.Always;
        }

        /// <summary>
        /// Returns the value the attributes that name the element of <paramref name="member"/> set <c>IsNullable</c> to,
        /// as the runtime library reads it: only a value that is written counts.
        /// </summary>
        /// <param name="member">The property or field.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="conflict">Set to <see langword="true"/> when one attribute sets it to <see langword="true"/> and another to <see langword="false"/>.</param>
        /// <returns>The value, or <see langword="null"/> when no attribute of the member that counts sets it.</returns>
        /// <remarks>
        /// The attribute is <c>XmlArrayAttribute</c> on a collection it wraps (<see cref="WrapperOf"/>), and otherwise
        /// the element attributes. A member with both is refused for its placements before either is read, so a wrapper's
        /// value is never weighed against an element's.
        /// </remarks>
        internal static bool? NillableIfSet(ISymbol member, KnownSymbols known, out bool conflict)
        {
            bool? value = null;
            conflict = false;
            var attributes = WrapperOf(member, known) is { } wrapper ? new List<AttributeData> { wrapper } : GetAttributes(member, known.ElementAttribute);
            foreach (var attribute in attributes)
            {
                foreach (var argument in attribute.NamedArguments)
                {
                    // A value that is not a bool is a compile error the compiler reports; the member is still typed.
                    if (argument.Key != AttributeArgumentNames.IsNullable || argument.Value.Value is not bool set)
                    {
                        continue;
                    }

                    conflict |= value is { } earlier && earlier != set;
                    value = set;
                }
            }

            return value;
        }

        /// <summary>
        /// Returns the <c>XmlArrayAttribute</c> of <paramref name="member"/> when it wraps the member's items, as the runtime
        /// library uses it: on a collection whose member names no converter of its own.
        /// </summary>
        /// <param name="member">The property or field.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The attribute, or <see langword="null"/> when the member has none or it says nothing about the member.</returns>
        /// <remarks>
        /// On any other member the runtime library passes the attribute over, its <c>IsNullable</c> with the rest.
        /// </remarks>
        internal static AttributeData? WrapperOf(ISymbol member, KnownSymbols known)
        {
            var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
            return GetAttribute(member, known.ArrayAttribute) is { } array
                && TypeGraphWalker.TryCollectionElement(type, known, out _)
                && GetAttribute(member, known.ConverterAttribute) is null
                ? array
                : null;
        }

        /// <summary>
        /// Returns a named argument as a bool.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="name">The argument name.</param>
        /// <returns>The flag.</returns>
        internal static bool GetBool(AttributeData attribute, string name)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key == name && argument.Value.Value is bool value)
                {
                    return value;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the fully qualified C# type name for use in generated source.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>The name, prefixed with <c>global::</c>; <c>object</c> for <see langword="dynamic"/>.</returns>
        /// <remarks>
        /// <see langword="dynamic"/> is <see cref="object"/> at run time and converts to it both ways, but <c>typeof(dynamic)</c>
        /// does not compile (CS1962), so generated code names it <c>object</c>.
        /// </remarks>
        internal static string FullName(ITypeSymbol type)
        {
            return type.TypeKind is TypeKind.Dynamic ? "object" : type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        /// <summary>
        /// Returns where a diagnostic about <paramref name="symbol"/> is reported: its first declaration, or no location.
        /// </summary>
        /// <param name="symbol">A type or a member.</param>
        /// <returns>The first of <see cref="ISymbol.Locations"/>, or <see cref="Location.None"/> when the symbol has none.</returns>
        /// <remarks>
        /// A symbol declared in source is in a file and one read from an assembly is in its metadata, but some have no
        /// location at all, such as the elements of a tuple that a referenced assembly declares.
        /// </remarks>
        internal static Location LocationOf(ISymbol symbol)
        {
            return symbol.Locations.Length > 0 ? symbol.Locations[0] : Location.None;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is a built-in scalar (or nullable scalar or enum).
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> for primitives, enums, strings, and the other built-in value types.</returns>
        /// <remarks>
        /// A scalar is a type the runtime library reads and writes as one text value with a converter of its own.
        /// Every <see cref="ScalarKind"/> is one, and so are an enumeration, <see cref="char"/>, binary data and the
        /// types in <see cref="TextValueTypeNames"/>, which the write fast path writes through their type info
        /// because the writer has no call of its own for them.
        /// </remarks>
        internal static bool IsScalar(ITypeSymbol type)
        {
            var root = UnwrapNullable(type);
            return root.TypeKind is TypeKind.Enum
                || root.SpecialType is SpecialType.System_Char
                || ScalarKinds.Of(root) is not ScalarKind.None
                || TextValueTypeNames.Contains(FullName(root))
                || root is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Byte };
        }

        /// <summary>
        /// Returns whether the annotations on a property, field or parameter say it never holds null.
        /// </summary>
        /// <param name="symbol">The property, field or parameter.</param>
        /// <param name="type">Its type, as the type that is serialized has it.</param>
        /// <param name="originalType">Its type in the declaration, where a type parameter is still a type parameter.</param>
        /// <param name="forRead">
        /// <see langword="true"/> for what the symbol returns, which <c>[MaybeNull]</c> and <c>[NotNull]</c> change;
        /// <see langword="false"/> for what it accepts, which <c>[AllowNull]</c> and <c>[DisallowNull]</c> change.
        /// </param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> when null is refused.</returns>
        /// <remarks>
        /// The answer is the one <c>System.Reflection.NullabilityInfoContext</c> gives at run time, which is what
        /// the reflection resolver reads. Code compiled without annotations says nothing, and neither does a type
        /// parameter with no <see langword="class"/>, <see langword="struct"/> or <see langword="notnull"/> constraint.
        /// A value type that is not <see cref="System.Nullable{T}"/> is never null, so it has nothing to refuse. The
        /// attributes are matched as reflection matches them, by name: every type of that name the compilation sees
        /// counts, so a copy an assembly declares for an older framework does too.
        /// </remarks>
        internal static bool RefusesNull(ISymbol symbol, ITypeSymbol type, ITypeSymbol originalType, bool forRead, KnownSymbols known)
        {
            if (type.IsValueType && type.OriginalDefinition.SpecialType is not SpecialType.System_Nullable_T)
            {
                return false;
            }

            var refuses = originalType is ITypeParameterSymbol parameter
                ? originalType.NullableAnnotation is NullableAnnotation.NotAnnotated
                    && (parameter.HasNotNullConstraint
                        || parameter.HasValueTypeConstraint
                        || (parameter.HasReferenceTypeConstraint && parameter.ReferenceTypeConstraintNullableAnnotation is NullableAnnotation.NotAnnotated))
                : !type.IsValueType && type.NullableAnnotation is NullableAnnotation.NotAnnotated;
            foreach (var attribute in symbol.GetAttributes())
            {
                if (KnownSymbols.IsOneOf(attribute.AttributeClass, forRead ? known.MaybeNullAttributes : known.AllowNullAttributes))
                {
                    refuses = false;
                }
                else if (KnownSymbols.IsOneOf(attribute.AttributeClass, forRead ? known.NotNullAttributes : known.DisallowNullAttributes))
                {
                    refuses = true;
                }
            }

            return refuses;
        }

        /// <summary>
        /// Returns the underlying type of a nullable value type, or <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>The non-nullable type.</returns>
        internal static ITypeSymbol UnwrapNullable(ITypeSymbol type)
        {
            return type is INamedTypeSymbol named
                && named.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                && named.TypeArguments.Length == 1
                ? named.TypeArguments[0]
                : type;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> inherits <paramref name="baseType"/>.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="baseType">The base type, from <see cref="KnownSymbols"/>, or null.</param>
        /// <returns><see langword="true"/> when it inherits; never when <paramref name="baseType"/> is null.</returns>
        internal static bool Inherits(INamedTypeSymbol type, INamedTypeSymbol? baseType)
        {
            for (var current = type.BaseType; current is not null; current = current.BaseType)
            {
                if (KnownSymbols.IsDefinition(current, baseType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the constructor argument at <paramref name="index"/> as a string.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <param name="index">The argument index.</param>
        /// <returns>The string, or null.</returns>
        internal static string? GetConstructorString(AttributeData attribute, int index)
        {
            if (index >= attribute.ConstructorArguments.Length)
            {
                return null;
            }

            return attribute.ConstructorArguments[index].Value as string;
        }

        #endregion

    }

}
