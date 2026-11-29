using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Incremental source generator for <c>XmlSerializerContext</c> metadata, write fast paths, and interceptors.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class SerializerGenerator : IIncrementalGenerator
    {

        #region Fields

        /// <summary>
        /// How a type is written in the signature of an interceptor: fully qualified, with the <c>?</c> of a
        /// nullable reference type, so the signature is the one the compiler compares it with.
        /// </summary>
        private static readonly SymbolDisplayFormat SignatureFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var contextResults = context.SyntaxProvider.ForAttributeWithMetadataName(
                SymbolHelpers.SerializableAttributeMetadataName,
                // A record is a class the attribute may be put on, and is never a context, so it is reported.
                static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
                static (syntaxContext, token) => TransformContext(syntaxContext.TargetSymbol, syntaxContext.TargetNode, KnownSymbols.Get(syntaxContext.SemanticModel.Compilation), token));

            // The result of a transform is split in two. The spec is equatable, so an edit that changes nothing a
            // context is made from leaves it equal and its source is not written again. A diagnostic is not: its
            // location is in the syntax tree of one run, which is what lets #pragma warning disable suppress it, so it
            // is never equal to the one before. The diagnostics go to an output of their own, which only reports them.
            var contextSpecs = contextResults
                .Select(static (result, _) => result.Spec)
                .Collect()
                .WithTrackingName(TrackingNames.ContextSpecs);
            var contextDiagnostics = contextResults
                .Select(static (result, _) => result.Diagnostics)
                .Collect()
                .WithTrackingName(TrackingNames.ContextDiagnostics);
            context.RegisterSourceOutput(contextSpecs, static (production, specs) => EmitContexts(production, specs));
            context.RegisterSourceOutput(contextDiagnostics, static (production, diagnostics) => ReportDiagnostics(production, diagnostics));

            var calls = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax invocation
                    && invocation.Expression is MemberAccessExpressionSyntax member
                    && member.Name.Identifier.ValueText is "Serialize" or "Deserialize",
                static (syntaxContext, token) => TransformInvocation(syntaxContext.Node, syntaxContext.SemanticModel, token));
            var interceptorsEnabled = context.ParseOptionsProvider.Combine(context.AnalyzerConfigOptionsProvider)
                .Select(static (pair, _) => InterceptorsAreEnabled(pair.Left, pair.Right));
            context.RegisterSourceOutput(
                calls.Collect().Combine(contextSpecs).Combine(interceptorsEnabled).WithTrackingName(TrackingNames.InterceptorInputs),
                static (production, pair) =>
                {
                    if (!pair.Right)
                    {
                        return;
                    }

                    EmitInterceptors(production, pair.Left.Left, pair.Left.Right);
                });
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns whether this compilation opted into interceptor rewrites.
        /// </summary>
        /// <param name="parseOptions">The parse options.</param>
        /// <param name="analyzerOptions">The analyzer config.</param>
        /// <returns><see langword="true"/> when interceptors should be emitted.</returns>
        internal static bool InterceptorsAreEnabled(ParseOptions parseOptions, AnalyzerConfigOptionsProvider analyzerOptions)
        {
            if (parseOptions is CSharpParseOptions csharp)
            {
                foreach (var feature in csharp.Features)
                {
                    if (feature.Key == "InterceptorsNamespaces"
                        && feature.Value.IndexOf("CloudNimble.Text.Xml.Generated", StringComparison.Ordinal) >= 0)
                    {
                        return true;
                    }
                }
            }

            analyzerOptions.GlobalOptions.TryGetValue("build_property.InterceptorsNamespaces", out var namespaces);
            return namespaces is not null && namespaces.IndexOf("CloudNimble.Text.Xml.Generated", StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Parses a context from one [XmlSerializable] application.
        /// </summary>
        /// <param name="targetSymbol">The symbol the attribute is applied to.</param>
        /// <param name="targetNode">The declaration the attribute is applied to.</param>
        /// <param name="known">The known types of the compilation the symbol is in.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The spec and diagnostics.</returns>
        internal static (ContextSpec? Spec, ImmutableArray<Diagnostic> Diagnostics) TransformContext(ISymbol targetSymbol, SyntaxNode targetNode, KnownSymbols known, CancellationToken token)
        {
            var diagnostics = new List<Diagnostic>();
            var type = ContextCollector.GetContextType(targetSymbol, targetNode, known, diagnostics, token);
            if (type is null)
            {
                return (null, diagnostics.ToImmutableArray());
            }

            var spec = ContextCollector.Build(type, known, diagnostics);
            return (spec, diagnostics.ToImmutableArray());
        }

        /// <summary>
        /// Emits generated contexts, skipping duplicate type symbols from multiple [XmlSerializable] attributes.
        /// </summary>
        /// <param name="context">The production context.</param>
        /// <param name="specs">The spec of each [XmlSerializable] application, or null where no context was found.</param>
        internal static void EmitContexts(SourceProductionContext context, ImmutableArray<ContextSpec?> specs)
        {
            var seen = new HashSet<string>();
            foreach (var candidate in specs)
            {
                if (candidate is not { } spec || !seen.Add(spec.ClrTypeName))
                {
                    continue;
                }

                context.AddSource(spec.HintName, ContextEmitter.Emit(spec));
            }
        }

        /// <summary>
        /// Reports the diagnostics found while the contexts were built, in the order they were found.
        /// </summary>
        /// <param name="context">The production context.</param>
        /// <param name="diagnostics">The diagnostics of each [XmlSerializable] application.</param>
        internal static void ReportDiagnostics(SourceProductionContext context, ImmutableArray<ImmutableArray<Diagnostic>> diagnostics)
        {
            foreach (var found in diagnostics)
            {
                foreach (var diagnostic in found)
                {
                    context.ReportDiagnostic(diagnostic);
                }
            }
        }

        /// <summary>
        /// Parses an <c>XmlSerializer</c> invocation into an interceptor spec.
        /// </summary>
        /// <param name="node">The syntax node the predicate passed.</param>
        /// <param name="semanticModel">The semantic model of the node's tree.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The spec, or null.</returns>
        internal static InterceptorSpec? TransformInvocation(SyntaxNode node, SemanticModel semanticModel, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (node is not InvocationExpressionSyntax invocation
                || invocation.Expression is not MemberAccessExpressionSyntax)
            {
                return null;
            }

            if (semanticModel.GetSymbolInfo(invocation, token).Symbol is not IMethodSymbol symbol)
            {
                return null;
            }

            var known = KnownSymbols.Get(semanticModel.Compilation);
            if (!KnownSymbols.IsDefinition(symbol.ContainingType, known.Serializer))
            {
                return null;
            }

            if (symbol.Name is not "Serialize" and not "Deserialize")
            {
                return null;
            }

            // The overloads that take a value or an input and then options: Serialize<T>(value, options) and
            // Deserialize<T>(input, options) for every kind of input.
            if (symbol.TypeArguments.Length != 1
                || symbol.Parameters.Length != 2
                || !KnownSymbols.IsDefinition(symbol.Parameters[1].Type, known.SerializerOptions))
            {
                return null;
            }

            // Only a call that passes no options is redirected. Options the caller passes say how the call
            // is to be done (their resolver, their converters, their naming), and a generated context would
            // replace all of that, so such a call runs exactly as it was written.
            if (invocation.ArgumentList.Arguments.Count != 1 || invocation.ArgumentList.Arguments[0].NameColon is { Name.Identifier.ValueText: "options" })
            {
                return null;
            }

            // Roslyn returns no location only for a callee that is not a name, a member access or a member
            // binding. The callee is a member access, as checked on entry, so there is always a location.
            var location = semanticModel.GetInterceptableLocation(invocation, token)!;

            // An interceptor must have the parameter types, the ref kinds, and the return type of the method
            // it stands in for, so they are taken from that method and not assumed.
            var input = symbol.Parameters[0];
            return new InterceptorSpec(
                location.Version,
                location.Data,
                symbol.Name is "Deserialize",
                SymbolHelpers.FullName(symbol.TypeArguments[0]),
                input.RefKind is RefKind.Ref ? "ref " : "",
                input.Type.ToDisplayString(SignatureFormat),
                symbol.ReturnType.ToDisplayString(SignatureFormat));
        }

        /// <summary>
        /// Emits interceptor source for call sites that match a generated context type.
        /// </summary>
        /// <param name="context">The production context.</param>
        /// <param name="calls">The call sites.</param>
        /// <param name="contexts">The spec of each [XmlSerializable] application, or null where no context was found.</param>
        internal static void EmitInterceptors(
            SourceProductionContext context,
            ImmutableArray<InterceptorSpec?> calls,
            ImmutableArray<ContextSpec?> contexts)
        {
            var list = new List<InterceptorSpec>();
            var specs = new List<ContextSpec>();
            foreach (var candidate in contexts)
            {
                if (candidate is { } spec)
                {
                    specs.Add(spec);
                }
            }

            foreach (var call in calls)
            {
                if (call is not { } candidate)
                {
                    continue;
                }

                foreach (var spec in specs)
                {
                    TypeSpec? match = null;
                    foreach (var type in spec.Types)
                    {
                        if (type.ClrTypeName == candidate.ValueTypeName)
                        {
                            match = type;
                            break;
                        }
                    }

                    if (match is not { } typeMatch)
                    {
                        continue;
                    }

                    list.Add(candidate with { ContextTypeName = spec.ClrTypeName, PropertyName = typeMatch.PropertyName });
                    break;
                }
            }

            var source = InterceptorEmitter.Emit(list);
            if (source is not null)
            {
                context.AddSource("XmlSerializerInterceptors.g.cs", source);
            }
        }

        #endregion

    }

}
