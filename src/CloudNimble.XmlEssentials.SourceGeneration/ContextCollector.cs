using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Builds <see cref="ContextSpec"/> values from [XmlSerializable] attributes.
    /// </summary>
    internal static class ContextCollector
    {

        #region Public Methods

        /// <summary>
        /// Parses a context type from one [XmlSerializable] syntax node. Returns null when the node is not a class.
        /// Diagnostics for a non-partial context are added to <paramref name="diagnostics"/>.
        /// </summary>
        /// <param name="targetSymbol">The symbol the attribute is applied to.</param>
        /// <param name="targetNode">The declaration the attribute is applied to.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The containing type symbol, or null.</returns>
        internal static INamedTypeSymbol? GetContextType(ISymbol targetSymbol, SyntaxNode targetNode, KnownSymbols known, List<Diagnostic> diagnostics, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (targetSymbol is not INamedTypeSymbol type)
            {
                return null;
            }

            var syntax = targetNode as ClassDeclarationSyntax;
            var isPartial = syntax is not null && syntax.Modifiers.Any(SyntaxKind.PartialKeyword);
            if (!isPartial || !SymbolHelpers.Inherits(type, known.ContextType))
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.ContextMustBePartial, type.Locations[0], type.ToDisplayString()));
                return null;
            }

            return type;
        }

        /// <summary>
        /// Builds a <see cref="ContextSpec"/> for <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The context type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <returns>The spec.</returns>
        internal static ContextSpec Build(INamedTypeSymbol type, KnownSymbols known, List<Diagnostic> diagnostics)
        {
            var optionsAttr = SymbolHelpers.GetAttribute(type, known.SourceGenerationOptionsAttribute);
            var options = ReadOptions(optionsAttr);
            var generationMode = optionsAttr is null ? GenerationMode.Default : (GenerationMode)SymbolHelpers.GetInt(optionsAttr, AttributeArgumentNames.GenerationMode, (int)GenerationMode.Default);
            var rootModes = new Dictionary<string, GenerationMode>();
            var roots = new List<(ITypeSymbol Type, string PropertyName)>();
            var names = new HashSet<string>();
            foreach (var attribute in type.GetAttributes())
            {
                if (!SymbolHelpers.Is(attribute, known.SerializableAttribute))
                {
                    continue;
                }

                // The type is the attribute's type argument, so it may be any closed type: an array or a
                // collection is listed like any other. One without a name of its own is named after its parts.
                var target = attribute.AttributeClass is { TypeArguments.Length: 1 } attributeClass ? attributeClass.TypeArguments[0] : null;
                if (target is null)
                {
                    continue;
                }

                var propertyName = SymbolHelpers.GetString(attribute, AttributeArgumentNames.TypeInfoPropertyName);
                if (string.IsNullOrEmpty(propertyName))
                {
                    propertyName = TypeGraphWalker.PropertyNameOf(target);
                }

                if (!names.Add(propertyName!))
                {
                    propertyName += names.Count.ToString();
                }

                // A mode on the attribute overrides the mode of the context for that type. Default says nothing.
                var mode = (GenerationMode)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.GenerationMode, (int)GenerationMode.Default);
                if (mode != GenerationMode.Default)
                {
                    rootModes[SymbolHelpers.FullName(SymbolHelpers.UnwrapNullable(target))] = mode;
                }

                roots.Add((target, propertyName!));
            }

            var walked = TypeGraphWalker.Walk(roots, options, emitSerialization: true, diagnostics, known, type.ContainingAssembly);
            var typed = new TypeSpec[walked.Length];
            for (var i = 0; i < typed.Length; i++)
            {
                typed[i] = walked[i].WithMode(rootModes.TryGetValue(walked[i].ClrTypeName, out var rootMode) ? rootMode : generationMode);
            }

            var types = new EquatableArray<TypeSpec>(typed);
            var accessibility = type.DeclaredAccessibility is Accessibility.Public ? "public" : "internal";
            var namespaceName = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
            return new ContextSpec(
                SymbolHelpers.FullName(type),
                type.Name,
                namespaceName,
                accessibility,
                generationMode,
                options,
                types);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reads <see cref="OptionsSpec"/> from <paramref name="attribute"/>.
        /// </summary>
        /// <param name="attribute">The attribute, or null.</param>
        /// <returns>The options.</returns>
        internal static OptionsSpec ReadOptions(AttributeData? attribute)
        {
            if (attribute is null)
            {
                return new OptionsSpec();
            }

            // An enumeration argument is read as a number and converted, because it is given as its underlying type.
            return new OptionsSpec
            {
                AttributeNamingPolicy = (KnownNamingPolicy)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.AttributeNamingPolicy, (int)KnownNamingPolicy.Unspecified),
                CharHandling = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.CharHandling, OptionsSpec.RuntimeDefault),
                DefaultCollectionMapping = (CollectionMapping)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.DefaultCollectionMapping, (int)CollectionMapping.Unwrapped),
                DefaultIgnoreCondition = (MemberIgnoreCondition)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.DefaultIgnoreCondition, (int)MemberIgnoreCondition.Never),
                DefaultNamespace = SymbolHelpers.GetString(attribute, AttributeArgumentNames.DefaultNamespace) ?? "",
                DefaultPropertyMapping = (PropertyMapping)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.DefaultPropertyMapping, (int)PropertyMapping.Element),
                ElementNamingPolicy = (KnownNamingPolicy)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.ElementNamingPolicy, (int)KnownNamingPolicy.Unspecified),
                EmitByteOrderMark = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.EmitByteOrderMark),
                EnumHandling = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.EnumHandling, OptionsSpec.RuntimeDefault),
                HasSeed = true,
                IgnoreReadOnlyFields = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.IgnoreReadOnlyFields),
                IgnoreReadOnlyProperties = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.IgnoreReadOnlyProperties),
                IncludeFields = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.IncludeFields),
                MaxDepth = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.MaxDepth, OptionsSpec.RuntimeDefault),
                MemberOrder = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.MemberOrder, OptionsSpec.RuntimeDefault),
                OmitXmlDeclaration = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.OmitXmlDeclaration),
                PreferredObjectCreationHandling = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.PreferredObjectCreationHandling, OptionsSpec.RuntimeDefault),
                PropertyNameCaseInsensitive = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.PropertyNameCaseInsensitive),
                PropertyNamingPolicy = (KnownNamingPolicy)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.PropertyNamingPolicy, (int)KnownNamingPolicy.Unspecified),
                RespectNullableAnnotations = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.RespectNullableAnnotations),
                UnknownTypeHandling = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.UnknownTypeHandling, OptionsSpec.RuntimeDefault),
                UtcOffsetHandling = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.UtcOffsetHandling, OptionsSpec.RuntimeDefault),
                WriteIndented = SymbolHelpers.GetBool(attribute, AttributeArgumentNames.WriteIndented),
                XmlVersion = SymbolHelpers.GetInt(attribute, AttributeArgumentNames.XmlVersion, OptionsSpec.RuntimeDefault),
            };
        }

        #endregion

    }

}
