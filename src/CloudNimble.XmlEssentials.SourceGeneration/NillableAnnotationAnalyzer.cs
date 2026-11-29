using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reports an <c>XmlElementAttribute.IsNullable</c> that the runtime library refuses, ignores, or cannot honour
    /// together with the rest of the member's attributes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It looks at every property and field, whether or not a generated context reaches its type, so a type that is
    /// only serialized through reflection is checked as well. On a member the binder does not map
    /// (<see cref="SymbolHelpers.IsMapped"/>) an <c>IsNullable</c> has no effect, and that is all that is reported. A
    /// member whose attributes put it in two places (<see cref="MemberPlacementAnalyzer.IsRefused"/>) is refused
    /// before its <c>IsNullable</c> is read, so nothing is reported for it here: <see cref="MemberPlacementAnalyzer"/>
    /// reports it.
    /// </para>
    /// <para>
    /// The rules are those of the runtime binder: a required member may be nil only when <c>IsNullable</c> is
    /// <see langword="true"/>, and any other member unless it is <see langword="false"/>, which also leaves a null
    /// out. Nothing here is reported by the generators as well.
    /// </para>
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NillableAnnotationAnalyzer : DiagnosticAnalyzer
    {

        #region Public Properties

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            XmlDiagnosticDescriptors.NillableTypeCannotBeNull,
            XmlDiagnosticDescriptors.NillableHasNoEffect,
            XmlDiagnosticDescriptors.NillableConflictsWithIgnore,
            XmlDiagnosticDescriptors.NillableDisagrees);

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeMember, SymbolKind.Property, SymbolKind.Field);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reports what is wrong with the <c>IsNullable</c> of one property or field.
        /// </summary>
        /// <param name="context">The symbol to look at.</param>
        internal static void AnalyzeMember(SymbolAnalysisContext context)
        {
            if (Check(context.Symbol, KnownSymbols.Get(context.Compilation)) is { } diagnostic)
            {
                context.ReportDiagnostic(diagnostic);
            }
        }

        /// <summary>
        /// Returns what is wrong with the <c>IsNullable</c> of a member.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="known">The known types of the compilation the member is in.</param>
        /// <returns>
        /// The diagnostic, or <see langword="null"/> when the member sets no <c>IsNullable</c>, sets one that counts, or
        /// is refused for its placements.
        /// </returns>
        internal static Diagnostic? Check(ISymbol member, KnownSymbols known)
        {
            var value = SymbolHelpers.NillableIfSet(member, known, out var conflict);
            if (value is null)
            {
                return null;
            }

            var name = member.ContainingType.ToDisplayString() + "." + member.Name;
            var location = member.Locations[0];
            if (!SymbolHelpers.IsMapped(member, known))
            {
                // Nothing the binder does with IsNullable happens to a member it does not map.
                return Diagnostic.Create(XmlDiagnosticDescriptors.NillableHasNoEffect, location, name, "the member is never read or written");
            }

            if (MemberPlacementAnalyzer.IsRefused(member, known))
            {
                // The binder refuses the member before it reads IsNullable, and MemberPlacementAnalyzer says why. An
                // element attribute, the only one with IsNullable, beside an attribute or text is such a member.
                return null;
            }

            if (conflict)
            {
                return Diagnostic.Create(XmlDiagnosticDescriptors.NillableDisagrees, location, name);
            }

            var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
            var ignore = SymbolHelpers.IgnoreCondition(member, type, known);
            var canHoldNull = !type.IsValueType
                || type.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                || TypeGraphWalker.TryCollectionElement(type, known, out _);
            if (!canHoldNull)
            {
                return value.Value
                    ? Diagnostic.Create(XmlDiagnosticDescriptors.NillableTypeCannotBeNull, location, name, type.ToDisplayString())
                    : Diagnostic.Create(XmlDiagnosticDescriptors.NillableHasNoEffect, location, name, "its type '" + type.ToDisplayString() + "' cannot be null");
            }

            var isRequired = member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }
                || SymbolHelpers.GetAttribute(member, known.RequiredAttribute) is not null;
            return (value.Value, isRequired, ignore) switch
            {
                (false, true, _) => Diagnostic.Create(XmlDiagnosticDescriptors.NillableConflictsWithIgnore, location, name, "a null is left out, because the element is never nil, and the document then misses a required member"),
                (false, false, MemberIgnoreCondition.Never) =>Diagnostic.Create(XmlDiagnosticDescriptors.NillableConflictsWithIgnore, location, name, "its ignore condition is Never, and a null is left out, because the element is never nil"),
                (true, true, MemberIgnoreCondition.WhenWritingDefault or MemberIgnoreCondition.WhenWritingNull) =>Diagnostic.Create(XmlDiagnosticDescriptors.NillableConflictsWithIgnore, location, name, "its ignore condition leaves a null out, and the document then misses a required member"),
                _ => null,
            };
        }

        #endregion

    }

}
