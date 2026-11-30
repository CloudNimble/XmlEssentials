using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reports an <c>IsNullable</c> of <c>XmlElementAttribute</c> or <c>XmlArrayAttribute</c> that the runtime library
    /// refuses, ignores, or cannot honour together with the rest of the member's attributes.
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
    /// The rules are those of the runtime binder. Required is about the element and nil about the value: a member whose
    /// type can hold null may be nil unless <c>IsNullable</c> is <see langword="false"/>, which also leaves a null out,
    /// or, on a required member, refuses it when it is written. <see langword="true"/> states that default. The
    /// <c>IsNullable</c> of <c>XmlArrayAttribute</c> counts only on a collection the attribute wraps
    /// (<see cref="SymbolHelpers.WrapperOf"/>). Nothing here is reported by the generators as well.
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
            const string WrapperName = "XmlArrayAttribute";
            var value = SymbolHelpers.NillableIfSet(member, known, out var conflict);
            var wraps = SymbolHelpers.WrapperOf(member, known) is not null;

            // An [XmlArray] that wraps nothing is passed over, IsNullable with it, so it is read here on its own.
            var passedOver = !wraps
                && SymbolHelpers.GetAttribute(member, known.ArrayAttribute) is { } array
                && SymbolHelpers.GetNullableBool(array, AttributeArgumentNames.IsNullable) is not null;
            if (value is null && !passedOver)
            {
                return null;
            }

            var attribute = wraps || value is null ? WrapperName : "XmlElementAttribute";
            var name = member.ContainingType.ToDisplayString() + "." + member.Name;
            var location = member.Locations[0];
            if (!SymbolHelpers.IsMapped(member, known))
            {
                // Nothing the binder does with IsNullable happens to a member it does not map.
                return Diagnostic.Create(XmlDiagnosticDescriptors.NillableHasNoEffect, location, attribute, name, "the member is never read or written");
            }

            if (MemberPlacementAnalyzer.IsRefused(member, known))
            {
                // The binder refuses the member before it reads IsNullable, and MemberPlacementAnalyzer says why. An
                // element attribute or a wrapper beside an attribute, text, or each other is such a member.
                return null;
            }

            if (value is null)
            {
                return Diagnostic.Create(XmlDiagnosticDescriptors.NillableHasNoEffect, location, WrapperName, name, "the member is not a collection that the attribute wraps");
            }

            if (conflict)
            {
                // Only element attributes can disagree: a member has one XmlArrayAttribute, and none beside an element.
                return Diagnostic.Create(XmlDiagnosticDescriptors.NillableDisagrees, location, name);
            }

            var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
            var canHoldNull = !type.IsValueType
                || type.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                || TypeGraphWalker.TryCollectionElement(type, known, out _);
            if (!canHoldNull)
            {
                // A collection can hold null, so only an element attribute reaches here.
                return value.Value
                    ? Diagnostic.Create(XmlDiagnosticDescriptors.NillableTypeCannotBeNull, location, name, type.ToDisplayString())
                    : Diagnostic.Create(XmlDiagnosticDescriptors.NillableHasNoEffect, location, attribute, name, "its type '" + type.ToDisplayString() + "' cannot be null");
            }

            // A required member that is never nil has no document for a null, and the writer refuses one; that is what
            // the member says, so it is not reported. A member that sets true states the default.
            var isRequired = RequiredMemberAnalyzer.IsRequired(member, known);
            return !value.Value && !isRequired && SymbolHelpers.IgnoreCondition(member, type, known) is MemberIgnoreCondition.Never
                ? Diagnostic.Create(XmlDiagnosticDescriptors.NillableConflictsWithIgnore, location, attribute, name, "its ignore condition is Never, and a null is left out, because the element is never nil")
                : null;
        }

        #endregion

    }

}
