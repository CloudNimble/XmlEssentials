using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The types the generator and the analyzer compare symbols with, resolved once for a compilation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A symbol is compared with these by <see cref="SymbolEqualityComparer.Default"/> on its
    /// <see cref="ISymbol.OriginalDefinition"/>, never by the text of its name. The metadata names are the constants at
    /// the top of <see cref="SymbolHelpers"/>.
    /// </para>
    /// <para>
    /// A type the compilation does not have is <see langword="null"/>, and nothing is equal to it. That is what a
    /// compilation without the runtime library gets: no attribute of the library is found, as none is on any of its
    /// symbols, and nothing is generated. A type of the base library the program cannot see is treated the same way.
    /// </para>
    /// <para>
    /// The instance holds symbols of one compilation, so it is made inside a transform or an analyzer callback, from
    /// the compilation that callback is given, and never flows into a pipeline output. <see cref="Get"/> keeps one per
    /// compilation for as long as the compilation lives.
    /// </para>
    /// </remarks>
    internal sealed class KnownSymbols
    {

        #region Fields

        /// <summary>
        /// One instance per compilation, dropped with the compilation.
        /// </summary>
        private static readonly ConditionalWeakTable<Compilation, KnownSymbols> Cache = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the nullable-state attributes that make a member allow null: every <c>AllowNullAttribute</c> the compilation sees.
        /// </summary>
        internal ImmutableArray<INamedTypeSymbol> AllowNullAttributes { get; }

        /// <summary>
        /// Gets <c>XmlArrayAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ArrayAttribute { get; }

        /// <summary>
        /// Gets <c>XmlArrayItemAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ArrayItemAttribute { get; }

        /// <summary>
        /// Gets <c>XmlArrayItemAttribute&lt;T&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? ArrayItemAttributeOfT { get; }

        /// <summary>
        /// Gets <c>XmlAttributeAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? AttributeAttribute { get; }

        /// <summary>
        /// Gets <c>System.Xml.Serialization.XmlIncludeAttribute</c>, which XMLESS reports a better attribute for.
        /// </summary>
        internal INamedTypeSymbol? BclXmlIncludeAttribute { get; }

        /// <summary>
        /// Gets <c>XmlCDataAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? CDataAttribute { get; }

        /// <summary>
        /// Gets the compilation the types were resolved in, which classifies the conversions between its types.
        /// </summary>
        internal Compilation Compilation { get; }

        /// <summary>
        /// Gets <c>XmlConstructorAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ConstructorAttribute { get; }

        /// <summary>
        /// Gets <c>XmlSerializerContext</c>.
        /// </summary>
        internal INamedTypeSymbol? ContextType { get; }

        /// <summary>
        /// Gets <c>XmlConverterAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ConverterAttribute { get; }

        /// <summary>
        /// Gets <c>XmlDerivedTypeAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? DerivedTypeAttribute { get; }

        /// <summary>
        /// Gets <c>XmlDerivedTypeAttribute&lt;T&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? DerivedTypeAttributeOfT { get; }

        /// <summary>
        /// Gets <c>System.Collections.Generic.IDictionary&lt;TKey, TValue&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? DictionaryInterface { get; }

        /// <summary>
        /// Gets the nullable-state attributes that make a member refuse null: every <c>DisallowNullAttribute</c> the compilation sees.
        /// </summary>
        internal ImmutableArray<INamedTypeSymbol> DisallowNullAttributes { get; }

        /// <summary>
        /// Gets <c>XmlElementAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ElementAttribute { get; }

        /// <summary>
        /// Gets <c>XmlElementAttribute&lt;T&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? ElementAttributeOfT { get; }

        /// <summary>
        /// Gets <c>XmlExtensionDataAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? ExtensionDataAttribute { get; }

        /// <summary>
        /// Gets <c>XmlIgnoreAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? IgnoreAttribute { get; }

        /// <summary>
        /// Gets <c>XmlIncludeAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? IncludeAttribute { get; }

        /// <summary>
        /// Gets <c>System.Collections.Generic.KeyValuePair&lt;TKey, TValue&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? KeyValuePair { get; }

        /// <summary>
        /// Gets the nullable-state attributes that make what a member returns possibly null: every <c>MaybeNullAttribute</c> the compilation sees.
        /// </summary>
        internal ImmutableArray<INamedTypeSymbol> MaybeNullAttributes { get; }

        /// <summary>
        /// Gets <c>XmlMixedAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? MixedAttribute { get; }

        /// <summary>
        /// Gets <c>XmlMixedContentItem</c>, the item of the only collection mixed content is read into.
        /// </summary>
        internal INamedTypeSymbol? MixedContentItem { get; }

        /// <summary>
        /// Gets <c>XmlMixedText</c>, the type the runtime library reads the text of mixed content as.
        /// </summary>
        internal INamedTypeSymbol? MixedText { get; }

        /// <summary>
        /// Gets the nullable-state attributes that make what a member returns never null: every <c>NotNullAttribute</c> the compilation sees.
        /// </summary>
        internal ImmutableArray<INamedTypeSymbol> NotNullAttributes { get; }

        /// <summary>
        /// Gets <c>XmlPolymorphicAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? PolymorphicAttribute { get; }

        /// <summary>
        /// Gets <c>XmlPropertyNameAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? PropertyNameAttribute { get; }

        /// <summary>
        /// Gets <c>XmlPropertyOrderAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? PropertyOrderAttribute { get; }

        /// <summary>
        /// Gets <c>System.Collections.Generic.IReadOnlyDictionary&lt;TKey, TValue&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? ReadOnlyDictionaryInterface { get; }

        /// <summary>
        /// Gets <c>XmlRequiredAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? RequiredAttribute { get; }

        /// <summary>
        /// Gets <c>XmlRootAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? RootAttribute { get; }

        /// <summary>
        /// Gets the types the runtime library reads and writes whatever a context lists: <c>XmlElement</c>,
        /// <c>XmlDocument</c>, <c>XmlNode</c> and <c>XmlElementNode</c>, each one the compilation has.
        /// </summary>
        internal ImmutableArray<INamedTypeSymbol> RuntimeTypes { get; }

        /// <summary>
        /// Gets <c>XmlSerializableAttribute&lt;T&gt;</c>.
        /// </summary>
        internal INamedTypeSymbol? SerializableAttribute { get; }

        /// <summary>
        /// Gets the namespace of the runtime library's serialization attributes, as the library declares it, or null.
        /// </summary>
        internal INamespaceSymbol? SerializationNamespace { get; }

        /// <summary>
        /// Gets <c>XmlSerializer</c>.
        /// </summary>
        internal INamedTypeSymbol? Serializer { get; }

        /// <summary>
        /// Gets <c>XmlSerializerOptions</c>.
        /// </summary>
        internal INamedTypeSymbol? SerializerOptions { get; }

        /// <summary>
        /// Gets <c>XmlSourceGenerationOptionsAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? SourceGenerationOptionsAttribute { get; }

        /// <summary>
        /// Gets <c>XmlTextAttribute</c>.
        /// </summary>
        internal INamedTypeSymbol? TextAttribute { get; }

        #endregion

        #region Constructors

        /// <summary>
        /// Resolves every type in <paramref name="compilation"/>.
        /// </summary>
        /// <param name="compilation">The compilation.</param>
        internal KnownSymbols(Compilation compilation)
        {
            AllowNullAttributes = compilation.GetTypesByMetadataName(SymbolHelpers.AllowNullAttribute);
            ArrayAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ArrayAttribute);
            ArrayItemAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ArrayItemAttribute);
            ArrayItemAttributeOfT = compilation.GetTypeByMetadataName(SymbolHelpers.ArrayItemAttributeOfT);
            AttributeAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.AttributeAttribute);
            BclXmlIncludeAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.BclXmlInclude);
            CDataAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.CDataAttribute);
            Compilation = compilation;
            ConstructorAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ConstructorAttribute);
            ContextType = compilation.GetTypeByMetadataName(SymbolHelpers.ContextType);
            ConverterAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ConverterAttribute);
            DerivedTypeAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.DerivedTypeAttribute);
            DerivedTypeAttributeOfT = compilation.GetTypeByMetadataName(SymbolHelpers.DerivedTypeAttributeOfT);
            DictionaryInterface = compilation.GetTypeByMetadataName(SymbolHelpers.DictionaryInterface);
            DisallowNullAttributes = compilation.GetTypesByMetadataName(SymbolHelpers.DisallowNullAttribute);
            ElementAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ElementAttribute);
            ElementAttributeOfT = compilation.GetTypeByMetadataName(SymbolHelpers.ElementAttributeOfT);
            ExtensionDataAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.ExtensionDataAttribute);
            IgnoreAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.IgnoreAttribute);
            IncludeAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.IncludeAttribute);
            KeyValuePair = compilation.GetTypeByMetadataName(SymbolHelpers.KeyValuePair);
            MaybeNullAttributes = compilation.GetTypesByMetadataName(SymbolHelpers.MaybeNullAttribute);
            MixedAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.MixedAttribute);
            MixedContentItem = compilation.GetTypeByMetadataName(SymbolHelpers.MixedContentItem);
            MixedText = compilation.GetTypeByMetadataName(SymbolHelpers.MixedText);
            NotNullAttributes = compilation.GetTypesByMetadataName(SymbolHelpers.NotNullAttribute);
            PolymorphicAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.PolymorphicAttribute);
            PropertyNameAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.PropertyNameAttribute);
            PropertyOrderAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.PropertyOrderAttribute);
            ReadOnlyDictionaryInterface = compilation.GetTypeByMetadataName(SymbolHelpers.ReadOnlyDictionaryInterface);
            RequiredAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.RequiredAttribute);
            RootAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.RootAttribute);
            RuntimeTypes = Resolve(compilation, SymbolHelpers.XmlElementType, SymbolHelpers.XmlDocumentType, SymbolHelpers.XmlNodeType, SymbolHelpers.XmlElementNodeType);
            SerializableAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.SerializableAttributeMetadataName);
            SerializationNamespace = SerializableAttribute?.ContainingNamespace;
            Serializer = compilation.GetTypeByMetadataName(SymbolHelpers.SerializerType);
            SerializerOptions = compilation.GetTypeByMetadataName(SymbolHelpers.SerializerOptionsType);
            SourceGenerationOptionsAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.SourceGenerationOptionsAttribute);
            TextAttribute = compilation.GetTypeByMetadataName(SymbolHelpers.TextAttribute);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the known types of <paramref name="compilation"/>, resolving them the first time it is asked for.
        /// </summary>
        /// <param name="compilation">The compilation.</param>
        /// <returns>The known types.</returns>
        internal static KnownSymbols Get(Compilation compilation)
        {
            return Cache.GetValue(compilation, static key => new KnownSymbols(key));
        }

        /// <summary>
        /// Returns whether the definition of <paramref name="type"/> is <paramref name="known"/>.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">A known type, or null when the compilation does not have it.</param>
        /// <returns><see langword="true"/> when both are the same type; never when <paramref name="known"/> is null.</returns>
        /// <remarks>
        /// <see cref="SymbolEqualityComparer.Equals(ISymbol, ISymbol)"/> is false for a null and a symbol, so a missing
        /// type needs no test of its own.
        /// </remarks>
        internal static bool IsDefinition(ITypeSymbol type, INamedTypeSymbol? known)
        {
            return SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, known);
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is one of <paramref name="known"/>, which are not generic.
        /// </summary>
        /// <param name="type">The type, or null.</param>
        /// <param name="known">Known types that are not generic, so a type is one of them as it is.</param>
        /// <returns><see langword="true"/> when the type is one of them; never when it is null.</returns>
        internal static bool IsOneOf(ITypeSymbol? type, ImmutableArray<INamedTypeSymbol> known)
        {
            foreach (var candidate in known)
            {
                if (SymbolEqualityComparer.Default.Equals(type, candidate))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Resolves each name the compilation has a type for.
        /// </summary>
        /// <param name="compilation">The compilation.</param>
        /// <param name="metadataNames">The metadata names.</param>
        /// <returns>The types found, in the order of the names.</returns>
        private static ImmutableArray<INamedTypeSymbol> Resolve(Compilation compilation, params string[] metadataNames)
        {
            var found = ImmutableArray.CreateBuilder<INamedTypeSymbol>(metadataNames.Length);
            foreach (var name in metadataNames)
            {
                if (compilation.GetTypeByMetadataName(name) is { } type)
                {
                    found.Add(type);
                }
            }

            return found.ToImmutable();
        }

        #endregion

    }

}
