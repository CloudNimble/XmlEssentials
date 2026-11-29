using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.SourceGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Runs <see cref="SerializerGenerator"/> and <see cref="XsdGenerator"/> against a snippet and returns the compilation result.
    /// </summary>
    internal static class GeneratorTestHost
    {

        #region Fields

        /// <summary>
        /// The .NET 11 reference assemblies and the runtime library, made once, when a test first asks for them.
        /// </summary>
        private static readonly Lazy<MetadataReference[]> Net11References = new(CreateNet11References);

        /// <summary>
        /// The platform assemblies of this process, made once, when they are first asked for.
        /// </summary>
        private static readonly Lazy<MetadataReference[]> PlatformAssemblies = new(CreatePlatformReferences);

        /// <summary>
        /// The platform and the runtime library, made once for every compilation of the run.
        /// </summary>
        /// <remarks>
        /// A reference is immutable, and Roslyn shares the metadata and the symbols it builds for one among the
        /// compilations that use that same instance. A new reference for each file in each test made every
        /// compilation read and bind the whole platform again, which took a test host past 10 GB.
        /// </remarks>
        private static readonly MetadataReference[] PlatformReferences = [.. PlatformOnlyReferences(), MetadataReference.CreateFromFile(typeof(XmlSerializer).Assembly.Location)];

        #endregion

        #region Public Methods

        /// <summary>
        /// Describes a diagnostic about an AdditionalFile: its severity, id and message, and where it points.
        /// </summary>
        /// <param name="diagnostic">The diagnostic.</param>
        /// <param name="files">The AdditionalFiles of the run, one of which the diagnostic is in.</param>
        /// <returns>
        /// <c>Severity Id: message @ path(line,character)-(line,character) text</c>, with the zero-based line span
        /// and the text of the file the span covers, so a span whose offsets disagree with its lines shows.
        /// </returns>
        internal static string Describe(Diagnostic diagnostic, IEnumerable<AdditionalText> files)
        {
            var span = diagnostic.Location.GetLineSpan();
            var text = files.Single(file => file.Path == span.Path).GetText()?.ToString() ?? "";
            return diagnostic.Severity + " " + diagnostic.Id + ": " + diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
                + " @ " + span.Path + span.Span + " " + text.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
        }

        /// <summary>
        /// Describes each XMLESS diagnostic of a run about its AdditionalFiles, as <see cref="Describe(Diagnostic, IEnumerable{AdditionalText})"/> does.
        /// </summary>
        /// <param name="diagnostics">The diagnostics of the run.</param>
        /// <param name="files">The AdditionalFiles of the run.</param>
        /// <returns>The descriptions, in the order the diagnostics were reported.</returns>
        internal static List<string> DescribeSchemaDiagnostics(IEnumerable<Diagnostic> diagnostics, IEnumerable<AdditionalText> files)
        {
            return [.. diagnostics.Where(d => d.Id.StartsWith("XMLESS", StringComparison.Ordinal)).Select(d => Describe(d, files))];
        }

        /// <summary>
        /// Returns metadata references for the generator host compilation.
        /// </summary>
        /// <returns>The references, the same instances on every call.</returns>
        internal static IEnumerable<MetadataReference> MetadataReferences()
        {
            return PlatformReferences;
        }

        /// <summary>
        /// Returns a reference for each platform assembly of this process, made once.
        /// </summary>
        /// <returns>The references, the same instances on every call.</returns>
        internal static MetadataReference[] PlatformOnlyReferences()
        {
            return PlatformAssemblies.Value;
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/>.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) Run(string source)
        {
            return Run(source, [], null);
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/> with AdditionalFiles.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <param name="additionalTexts">The AdditionalFiles.</param>
        /// <param name="optionsProvider">Optional analyzer config (AdditionalFile metadata and global options).</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) Run(
            string source,
            IEnumerable<AdditionalText> additionalTexts,
            AnalyzerConfigOptionsProvider? optionsProvider)
        {
            return Run(source, additionalTexts, optionsProvider, interceptors: true);
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/> with AdditionalFiles.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <param name="additionalTexts">The AdditionalFiles.</param>
        /// <param name="optionsProvider">Optional analyzer config (AdditionalFile metadata and global options).</param>
        /// <param name="interceptors">Whether the compilation opts into interceptor rewrites.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) Run(
            string source,
            IEnumerable<AdditionalText> additionalTexts,
            AnalyzerConfigOptionsProvider? optionsProvider,
            bool interceptors)
        {
            return Run(source, additionalTexts, optionsProvider, interceptors, []);
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/>, which may use the types of other assemblies.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <param name="additionalTexts">The AdditionalFiles.</param>
        /// <param name="optionsProvider">Optional analyzer config (AdditionalFile metadata and global options).</param>
        /// <param name="interceptors">Whether the compilation opts into interceptor rewrites.</param>
        /// <param name="references">Assemblies the source refers to besides the platform and the runtime library.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) Run(
            string source,
            IEnumerable<AdditionalText> additionalTexts,
            AnalyzerConfigOptionsProvider? optionsProvider,
            bool interceptors,
            IEnumerable<MetadataReference> references)
        {
            return RunWith(source, additionalTexts, optionsProvider, interceptors, MetadataReferences().Concat(references));
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/> compiled against the .NET 11 reference assemblies, whatever
        /// runtime hosts the test.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        /// <remarks>
        /// The generators read the compilation, not the runtime they run in, so what they generate for the base
        /// library of .NET 11 can be checked on every host. The generated code is not run.
        /// </remarks>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) RunOnNet11(string source)
        {
            return RunWith(source, [], null, interceptors: true, Net11References.Value);
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/> compiled against the platform alone, without the runtime library.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        /// <remarks>
        /// A project can reference the generator without the library, as a project that takes the analyzers from a
        /// package with no reference to the library does. None of the library's types are in such a compilation.
        /// </remarks>
        internal static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) RunWithoutRuntimeLibrary(string source)
        {
            return RunWith(source, [], null, interceptors: true, PlatformOnlyReferences());
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Creates a reference for each .NET 11 reference assembly of the SDK that built the tests, and for the runtime library.
        /// </summary>
        /// <returns>The references.</returns>
        /// <remarks>
        /// The runtime library is its net11.0 build, which has the members a closed type is generated with, whatever
        /// build the test host loads.
        /// </remarks>
        private static MetadataReference[] CreateNet11References()
        {
            var directory = Metadata("Net11ReferenceAssemblies");
            return [.. Directory.GetFiles(directory, "*.dll").Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)), MetadataReference.CreateFromFile(Metadata("Net11RuntimeLibrary"))];
        }

        /// <summary>
        /// Creates a reference for each assembly this process trusts but the runtime library, which the test
        /// project references and so is one of them.
        /// </summary>
        /// <returns>The references.</returns>
        private static MetadataReference[] CreatePlatformReferences()
        {
            var references = new List<MetadataReference>();
            var assemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
            var library = Path.GetFullPath(typeof(XmlSerializer).Assembly.Location);
            foreach (var path in assemblies.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(path) || string.Equals(Path.GetFullPath(path), library, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                references.Add(MetadataReference.CreateFromFile(path));
            }

            return [.. references];
        }

        /// <summary>
        /// Returns a value the test project writes into the test assembly as <see cref="AssemblyMetadataAttribute"/>.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The value.</returns>
        /// <exception cref="InvalidOperationException">The test assembly has no value for <paramref name="key"/>.</exception>
        private static string Metadata(string key)
        {
            return typeof(GeneratorTestHost).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .SingleOrDefault(attribute => attribute.Key == key)?.Value
                ?? throw new InvalidOperationException($"The test assembly has no '{key}' metadata.");
        }

        /// <summary>
        /// Runs both generators on <paramref name="source"/> compiled against <paramref name="references"/>.
        /// </summary>
        /// <param name="source">The consumer C#.</param>
        /// <param name="additionalTexts">The AdditionalFiles.</param>
        /// <param name="optionsProvider">Optional analyzer config (AdditionalFile metadata and global options).</param>
        /// <param name="interceptors">Whether the compilation opts into interceptor rewrites.</param>
        /// <param name="references">Every assembly the compilation references, the platform included.</param>
        /// <returns>The updated compilation, diagnostics, and generated trees.</returns>
        private static (Compilation Compilation, ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<SyntaxTree> Generated) RunWith(
            string source,
            IEnumerable<AdditionalText> additionalTexts,
            AnalyzerConfigOptionsProvider? optionsProvider,
            bool interceptors,
            IEnumerable<MetadataReference> references)
        {
            var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
            if (interceptors)
            {
                parseOptions = parseOptions.WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "CloudNimble.Text.Xml.Generated")]);
            }
            var compilation = CSharpCompilation.Create(
                "GeneratorTests",
                [CSharpSyntaxTree.ParseText(SourceText.From(source), parseOptions)],
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var texts = additionalTexts as AdditionalText[] ?? [.. additionalTexts];
            var driver = CSharpGeneratorDriver.Create(
                [new SerializerGenerator().AsSourceGenerator(), new XsdGenerator().AsSourceGenerator()],
                additionalTexts: texts,
                parseOptions: parseOptions,
                optionsProvider: optionsProvider);
            driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
            var generated = output.SyntaxTrees.Where(tree => tree != compilation.SyntaxTrees.First()).ToImmutableArray();
            // Whatever a test is about, nothing the generators emit may use a member that needs reflection.
            GeneratedCodeChecks.MustNeedNoReflection(output, generated);
            return (output, diagnostics.AddRange(output.GetDiagnostics()), generated);
        }

        #endregion

    }

}
