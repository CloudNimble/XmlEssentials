using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reports a property or field whose attributes put it in two places in the document, which the runtime library
    /// refuses.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each attribute of the library that says where a member goes has a <see cref="MemberPlacement"/>, and two
    /// attributes of different placements are reported: the runtime binder refuses the member when its type is first
    /// used. <c>[XmlArrayItem]</c> names the items of a collection that is in a wrapper or is not, so it goes with
    /// <c>[XmlElement]</c> and with <c>[XmlArray]</c>. Every other pair, <c>[XmlExtensionData]</c> with any other
    /// placement among them, is refused.
    /// </para>
    /// <para>
    /// It looks at every property and field the binder maps (<see cref="SymbolHelpers.IsMapped"/>), whether or not a
    /// generated context reaches its type: the reflection resolver and a generated context bind a member by the same
    /// rules, and the write fast path of a context binds the type first. A member the binder does not map, one that is
    /// <c>[XmlIgnore]</c> or is not public and not <c>[XmlInclude]</c> among them, is turned away before its placements
    /// are looked at, so it is not reported. Only the attributes declared on the member itself count, as for the binder.
    /// </para>
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MemberPlacementAnalyzer : DiagnosticAnalyzer
    {

        #region Fields

        /// <summary>
        /// The suffix of the name of every attribute class of the library.
        /// </summary>
        private const string AttributeSuffix = "Attribute";

        /// <summary>
        /// The number of placements.
        /// </summary>
        private static readonly int PlacementCount = (int)MemberPlacement.Items + 1;

        #endregion

        #region Public Properties

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(XmlDiagnosticDescriptors.ConflictingPlacement);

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
        /// Reports each pair of attributes of one property or field that put it in different places.
        /// </summary>
        /// <param name="context">The symbol to look at.</param>
        internal static void AnalyzeMember(SymbolAnalysisContext context)
        {
            foreach (var diagnostic in Check(context.Symbol, KnownSymbols.Get(context.Compilation)))
            {
                context.ReportDiagnostic(diagnostic);
            }
        }

        /// <summary>
        /// Returns a diagnostic for each pair of attributes of a member that put it in different places.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="known">The known types of the compilation the member is in.</param>
        /// <returns>
        /// The diagnostics, one for each pair of placements the member has that do not go together, the earlier
        /// placement first; empty when its attributes agree.
        /// </returns>
        internal static List<Diagnostic> Check(ISymbol member, KnownSymbols known)
        {
            // The binder turns a member it does not map away before it looks at its placements.
            if (!SymbolHelpers.IsMapped(member, known))
            {
                return [];
            }

            var diagnostics = new List<Diagnostic>();
            var name = member.ContainingType.ToDisplayString() + "." + member.Name;
            foreach (var (one, other) in ConflictingPairs(member, known))
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.ConflictingPlacement, member.Locations[0], name, DisplayName(one), DisplayName(other)));
            }

            return diagnostics;
        }

        /// <summary>
        /// Returns each pair of attributes of a member that put it in places that do not go together.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// The first attribute of each of two placements, the earlier placement first, for every pair of placements
        /// the member has that do not go together; empty when its attributes agree.
        /// </returns>
        /// <remarks>
        /// This is the rule the binder refuses a member by. It does not ask whether the binder maps the member at
        /// all: <see cref="SymbolHelpers.IsMapped"/> does.
        /// </remarks>
        internal static List<(AttributeData One, AttributeData Other)> ConflictingPairs(ISymbol member, KnownSymbols known)
        {
            var first = new AttributeData?[PlacementCount];
            foreach (var attribute in member.GetAttributes())
            {
                if (PlacementOf(attribute, known) is not { } placement)
                {
                    continue;
                }

                first[(int)placement] ??= attribute;
            }

            var pairs = new List<(AttributeData One, AttributeData Other)>();
            for (var earlier = 0; earlier < PlacementCount; earlier++)
            {
                if (first[earlier] is not { } one)
                {
                    continue;
                }

                for (var later = earlier + 1; later < PlacementCount; later++)
                {
                    if (first[later] is not { } other || GoTogether((MemberPlacement)earlier, (MemberPlacement)later))
                    {
                        continue;
                    }

                    pairs.Add((one, other));
                }
            }

            return pairs;
        }

        /// <summary>
        /// Returns the name of an attribute as it is written on a member.
        /// </summary>
        /// <param name="attribute">An attribute of the library.</param>
        /// <returns>The name of its class without the <c>Attribute</c> suffix, with its type arguments.</returns>
        internal static string DisplayName(AttributeData attribute)
        {
            // An attribute that has a placement is one of the library's, whose class is known.
            var attributeClass = attribute.AttributeClass!;
            var name = attributeClass.Name.Substring(0, attributeClass.Name.Length - AttributeSuffix.Length);
            return attributeClass.IsGenericType
                ? name + "<" + string.Join(", ", attributeClass.TypeArguments.Select(static argument => argument.ToDisplayString())) + ">"
                : name;
        }

        /// <summary>
        /// Returns whether two placements describe one member together.
        /// </summary>
        /// <param name="earlier">The placement the binder looks at first.</param>
        /// <param name="later">The other placement.</param>
        /// <returns>
        /// <see langword="true"/> for the items of a collection with its elements or its wrapper, which name the
        /// items of the collection those say where to put.
        /// </returns>
        internal static bool GoTogether(MemberPlacement earlier, MemberPlacement later)
        {
            return later is MemberPlacement.Items && earlier is MemberPlacement.Element or MemberPlacement.Wrapper;
        }

        /// <summary>
        /// Returns whether the binder refuses a member for its placements.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> when two of its attributes put it in places that do not go together.</returns>
        /// <remarks>
        /// The other analyzers ask this so that they say nothing more of a member the binder refuses, whose other
        /// attributes it never reads.
        /// </remarks>
        internal static bool IsRefused(ISymbol member, KnownSymbols known)
        {
            return ConflictingPairs(member, known).Count > 0;
        }

        /// <summary>
        /// Returns the placement of an attribute.
        /// </summary>
        /// <param name="attribute">An attribute of a member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The placement, or <see langword="null"/> for an attribute that says nothing about where the member goes.</returns>
        internal static MemberPlacement? PlacementOf(AttributeData attribute, KnownSymbols known)
        {
            return SymbolHelpers.Is(attribute, known.ExtensionDataAttribute) ? MemberPlacement.ExtensionData
                : SymbolHelpers.Is(attribute, known.MixedAttribute) ? MemberPlacement.Mixed
                : SymbolHelpers.Is(attribute, known.TextAttribute) || SymbolHelpers.Is(attribute, known.CDataAttribute) ? MemberPlacement.Text
                : SymbolHelpers.Is(attribute, known.AttributeAttribute) ? MemberPlacement.Attribute
                : SymbolHelpers.Is(attribute, known.ElementAttribute) ? MemberPlacement.Element
                : SymbolHelpers.Is(attribute, known.ArrayAttribute) ? MemberPlacement.Wrapper
                : SymbolHelpers.Is(attribute, known.ArrayItemAttribute) ? MemberPlacement.Items
                : null;
        }

        #endregion

    }

}
