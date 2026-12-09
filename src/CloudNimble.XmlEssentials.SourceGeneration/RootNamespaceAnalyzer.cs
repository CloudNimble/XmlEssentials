using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reports an <c>[XmlRoot]</c> that sets <c>InheritNamespace</c> where the runtime library refuses it: together with a
    /// <c>Namespace</c>, or on a type that has no base class to inherit a namespace from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The runtime library resolves the namespace of a document element in <c>XmlTypeInfo.RootNamespace</c> when the
    /// metadata of the type is created, for the reflection resolver and a generated context alike, and throws an
    /// <c>InvalidOperationException</c> for either shape. This analyzer reports the same two shapes by the same rule, for
    /// every class, structure and interface in the compilation, whether or not a generated context lists it.
    /// </para>
    /// <para>
    /// A namespace is specified when its value is not <see langword="null"/>, so <c>Namespace = ""</c> (no namespace) is
    /// reported with <c>InheritNamespace = true</c> and <c>Namespace = null</c> is not: reflection cannot tell an argument
    /// that was not written from one written as <see langword="null"/>, and the two rules must agree. A type has a base
    /// class to inherit from when it is a class whose base class is not <see cref="object"/>, as the runtime library
    /// decides it. When both shapes apply, only
    /// the first is reported, as the runtime library refuses the type for the first.
    /// </para>
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class RootNamespaceAnalyzer : DiagnosticAnalyzer
    {

        #region Public Properties

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            XmlDiagnosticDescriptors.RootNamespaceAndInheritNamespace,
            XmlDiagnosticDescriptors.InheritNamespaceWithoutBaseClass);

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reports the <c>[XmlRoot]</c> of one type when the runtime library refuses it.
        /// </summary>
        /// <param name="context">The symbol to look at.</param>
        internal static void AnalyzeType(SymbolAnalysisContext context)
        {
            if (Check((INamedTypeSymbol)context.Symbol, KnownSymbols.Get(context.Compilation)) is { } diagnostic)
            {
                context.ReportDiagnostic(diagnostic);
            }
        }

        /// <summary>
        /// Returns the diagnostic for the <c>[XmlRoot]</c> of a type that the runtime library refuses.
        /// </summary>
        /// <param name="type">A type.</param>
        /// <param name="known">The known types of the compilation the type is in.</param>
        /// <returns>
        /// XMLESS3100 when the attribute sets <c>InheritNamespace</c> and a <c>Namespace</c> that is not
        /// <see langword="null"/>; XMLESS3101 when it sets <c>InheritNamespace</c> on a type with no base class to inherit
        /// from; otherwise <see langword="null"/>.
        /// </returns>
        internal static Diagnostic? Check(INamedTypeSymbol type, KnownSymbols known)
        {
            if (SymbolHelpers.GetAttribute(type, known.RootAttribute) is not { } attribute
                || !SymbolHelpers.GetBool(attribute, AttributeArgumentNames.InheritNamespace))
            {
                return null;
            }

            if (SymbolHelpers.GetString(attribute, AttributeArgumentNames.Namespace) is not null)
            {
                return Diagnostic.Create(XmlDiagnosticDescriptors.RootNamespaceAndInheritNamespace, type.Locations[0], type.ToDisplayString());
            }

            return HasBaseClass(type)
                ? null
                : Diagnostic.Create(XmlDiagnosticDescriptors.InheritNamespaceWithoutBaseClass, type.Locations[0], type.ToDisplayString());
        }

        /// <summary>
        /// Returns whether a type has a base class whose namespace it can inherit.
        /// </summary>
        /// <param name="type">A type.</param>
        /// <returns>
        /// <see langword="true"/> for a class whose base class is not <see cref="object"/>; <see langword="false"/> for a
        /// structure, an interface, and a class that derives directly from <see cref="object"/>.
        /// </returns>
        internal static bool HasBaseClass(INamedTypeSymbol type)
        {
            // An interface has no base type; a structure's is System.ValueType. [XmlRoot] cannot be put on anything else
            // that is not a class.
            return !type.IsValueType && type.BaseType is { SpecialType: not SpecialType.System_Object };
        }

        #endregion

    }

}
