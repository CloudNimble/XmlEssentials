# Testing strategy

Part of the [XmlEssentials spec](README.md).

MSTest 4, FluentAssertions 6, method-level parallel, **MTP** host, `Breakdance.Assemblies` 10 (preview) baselines, `InternalsVisibleTo` the matching test assembly (runtime → `CloudNimble.XmlEssentials.Tests`, generator → `CloudNimble.XmlEssentials.Tests.SourceGeneration`).

## Rules

1. **Specifications are the oracle.** XML 1.0 Fifth Edition, XML 1.1 Second Edition, Namespaces in XML 1.0 / 1.1, and XML Schema Part 2. [XML fidelity](02-xml-fidelity.md) lists every deliberate departure. A test may not encode behavior those documents contradict; if the parser accepts what they reject, the parser is wrong.
2. **Assertions are exact.** Output is compared whole: `.Should().Be(...)` on the complete string, `SequenceEqual` on the complete bytes, `.Should().Equal(...)` on the complete token list. `Contain`, `StartWith`, `EndWith`, `Match`, `IndexOf`, and length-only checks on XML output are not allowed. They pass when attributes are reordered, namespaces dropped, whitespace injected, or text double-escaped, and each of those was a real defect here that a substring assertion hid. The one exception is locating a specific portion of a large fixture document, and a pinned count or digest is still preferred.
3. **Properties over examples.** A handful of hand-picked inputs is not a test of a tokenizer. Every reader change must hold at every byte split; every writer and DOM change must round-trip.
4. **Independent expectations.** Expected values for real documents come from a different implementation (`System.Xml.XmlReader`, run in a script outside the runtime and the tests), never from this library's own output.
5. **Testing for coverage is not allowed. Every test must be real, at all times.** A test exists because it states a behavior a caller depends on: a rule from the specifications, a documented contract, or a defect that happened. It is named for that behavior and asserts the exact result. A test written to reach a line or branch is not allowed, whatever it asserts, and neither is an existing test padded with extra inputs for the same purpose. The 100% line and branch gate measures the tests; it is never the reason for one. When the gate reports an uncovered line or branch, there are only two correct responses:
   - A meaningful input reaches it. Then a real behavior is untested: write the test for that behavior.
   - No meaningful input reaches it. Then it is dead code: delete it. Do not exclude it (`[ExcludeFromCodeCoverage]`, gate exceptions) and do not lower the gate.
6. No mocks. No `System.Xml` in the test assembly. The generator tests are the one exception, and only where a generator internal takes an `XElement`: they build one, or read one with `XsdParser.ReadDocument`, to hand it over.
7. **Tests are true on every OS.** Default `NewLine` is `Environment.NewLine`: expected strings for default options are built from that value. A test that cares about a specific ending sets `NewLine` to `"\n"` or `"\r\n"` and asserts that exact form. Expected numbers and dates are formatted with `CultureInfo.InvariantCulture`. Native AOT executable names and CoreCLR library names are chosen by OS (`.exe` / `coreclr.dll` on Windows, no extension / `libcoreclr.so` on Linux, no extension / `libcoreclr.dylib` on macOS); the managed DLL name is written out, never `Path.ChangeExtension`. Any test that starts `dotnet` or a published executable (`XmlAotPublishTests`, `XmlPackageTests`) starts it through `CoverageChildProcess.Run` in `CloudNimble.XmlEssentials.Tests.Shared`, which removes `CORECLR_ENABLE_PROFILING*`, `CORECLR_PROFILER*`, `CODE_COVERAGE_*`, and `MicrosoftInstrumentationEngine_*` from the child environment. Paths go through `Path.Combine`. Fixtures stay `-text` in `.gitattributes`. `Tests.Shared` is `IsTestProject=false` and writes no Cobertura file.

## Suites

| Suite | Tests | Content |
| --- | --- | --- |
| W3C conformance | `XmlConformanceSuiteTests` | The W3C XML Conformance Test Suite manifests for XML 1.1 and Namespaces 1.0 / 1.1 (283 cases run: XML 1.0 from xmltest, Sun, IBM, and the Edinburgh errata; XML 1.1; Namespaces 1.0 and 1.1), manifests read with `Utf8XmlReader`. `not-wf` and `error` must throw; `valid` and `invalid` must read, read identically in 1- and 3-byte chunks, and survive `WriteTo`. 205 are UTF-8 without a DTD and are judged on well-formedness; the 78 that need a DTD or another encoding must be rejected with the documented message. Cases whose `EDITION` excludes 5 must read, because the Fifth Edition relaxed those name rules. |
| Conformance (curated) | `Utf8XmlReaderXmlConfTests`, `...WellFormedTests`, `...MalformedTests` | Inline cases for EOL (NEL/LS in 1.1), attribute-value normalization, NameStartChar, RestrictedChar, prefix undeclaration, and every rejected construct. |
| Real documents | `XmlFixtureDocumentTests` | 14 documents from the quick-xml and pugixml test suites and one podcast feed (WordprocessingML, OpenDocument, RSS, RPM metadata, config, a 10,001-element file). Element / attribute / comment / PI counts and SHA-256 digests of names, attributes, and text are checked against `Baselines/FixtureMetrics.txt`, which `FixtureBaselines.WriteFixtureMetrics` writes with an independent reader (`System.Xml.XmlReader`) when baselines are generated. Each is also read in 7-, 251-, and 4096-byte chunks, and in 1-byte chunks when it is no longer than 20,000 bytes, and written back through the DOM. Five more are rejection cases (KOI8-R, Latin-1, DOCTYPE). |
| A real feed, typed | `XmlPodcastFeedTests`, types in `POCOs/Podcast` | A podcast feed of 56 episodes (`Fixtures/captivate/whatsyourstorypod.rss`, 550 KB; also a row of `XmlFixtureDocumentTests`). Every attribute and every element with text, 1,364 values, is checked against `Baselines/PodcastFeedValues.txt`, which `FixtureBaselines.WritePodcastFeedValues` writes with `System.Xml.Linq` when baselines are generated: as the reader reports them, after a copy from reader to writer, as `XmlSerializer` reads them into typed members (a GUID, RSS dates with a converter, numbers, booleans, CDATA members with a converter), and after the serializer writes them back. The reader-to-writer copy is the feed byte for byte but for the case of the encoding name and quotation marks and apostrophes written as themselves. The serializer's output has every episode's elements, attributes, text and CDATA sections in the feed's order; the second `atom:link` of the channel moves next to the first. Given the feed's prefixes (`XmlDocument.DiscoverNamespaces`), or `KnownNamespaces.Podcast`, the output is the feed's own text from the first episode to the end, but for the same quotation marks and apostrophes. Reflection only: the test project does not run the generator over its own types. |
| Large documents | `XmlLargeDocumentTests` | A generated ledger export (`LedgerDump`) of the shape a finance or ERP system writes: 3,000 entries of 40 attributes with five line items of 12 each, over 4 MB, with and without one element a line and CRLF line ends. The expected tokens are written from the same values as the document, not by a reader. Read in one pass and in blocks of 4 KB, 64 KB and 1 MB; read with the layout skipped; parsed by the DOM and written back with the same tokens, then byte for byte. Elements at the default limit of 1,000 attributes and, with `MaxAttributeCount` raised, of 5,000 (reader, DOM lookups of every attribute, writer). `TrySkip` on a block cut at over a hundred places inside a 1,000-attribute element whose children have 1,000 each. An attribute value of 1 MB and a text node of 8 MB that both need decoding. 50,000 records (over 9 MB) through `DeserializeAsyncEnumerable` in 8 KB reads and back out byte for byte. |
| Reader resumability | `Utf8XmlReaderSplitTests`, `Utf8XmlReaderResumeTests` | Documents split at **every byte offset**; the resumed token stream must equal the single pass. Covers default-namespace nesting and undeclaration, two prefixes on one URI, character references, 1.1 constructs, and multi-byte characters in names, text, comments, PIs, CDATA, and attribute values. |
| Round trip | `XmlRoundTripTests` | Writer → reader: 3000 seeded values per XML version, built from every character that needs care (markup, quotes, TAB/LF/CR, `]]>`, NEL/LS, non-BMP, 1.1 RestrictedChar), written as text and attribute from `string` and UTF-8, and read back exactly; the DOM then writes the same bytes. DOM → writer: documents that must come back byte for byte, and documents where only non-infoset details may change. |
| Layout settings | `XmlWriterStyleTests` | `EmptyElementStyle`, `AttributeStyle` and `NewLine` through every route: each way the writer has of writing an element, the serializer, `XmlDocument.WriteTo` and `XmlNode.WriteTo` give the same bytes under each value, and what is written reads back unchanged. Line breaks under XML 1.0 and 1.1. A project file changed in one place is written back with only that change. A generated context is covered by `LayoutSettings_AreFollowedByAGeneratedContext` in `XmlSerializerGeneratedOptionsTests`. |
| Robustness | `XmlRoundTripTests.Reader_MalformedInput_OnlyEverThrowsXmlException` | 20,000 seeded mutations. Only `XmlException` may escape; a split read must agree with the single pass on accept, reject, and tokens; an accepted document must be stable under `WriteTo`. |
| Typed values | `XmlLexicalTests` | Valid and invalid lexical forms for every XSD type, each run through `XmlLexical`, `Utf8XmlReader`, and `XmlElement`. |
| Writer | `Utf8XmlWriter*Tests` | Exact output; default **no** BOM; `EmitByteOrderMark` emits `EF BB BF` once then declaration; `MaxAttributeCount` / `MaxNameByteCount`; indentation never inside character data. |
| DOM | `XmlDocument*Tests`, `XmlNodeTests` | Nested `XmlElement.Enumerator`; `XmlDeclarationInfo`; Dispose throws; document-order row store. |
| Allocation | `*AllocationTests` | `GC.GetAllocatedBytesForCurrentThread` around drain, write, navigate, typed getters, and `WriteTo`. A 0 B claim needs one of these. |
| CDATA members | `XmlSerializerCDataTests`, `XmlSerializerGeneratedCDataTests` | Every scalar kind `[XmlText]` takes, written as `[XmlCData]` under a culture that writes `1,5` and `14.03.2026`, holds the text `[XmlText]` writes and reads back; member, options and string converters; converters that write markup, sections or nothing; XML 1.0 and 1.1; reflection, generated metadata and the write fast path give one document. |
| Naming policies | `XmlNamingPolicyTests`, `NamingPolicyTableTests`, `XmlSerializerGeneratedNamingTests` | Each built-in policy against `System.Text.Json.JsonNamingPolicy` of the same name over a table of names and 5,000 random identifiers (fixed seed); the generator's `Naming.Convert` against the same table as literals; generated contexts against the names. |
| Type names | `XmlSerializerRootInheritanceTests`, `XmlSerializerGeneratedTypeNameTests` | `[XmlRoot]` names only its own type, as a probe of `System.Xml.Serialization` on .NET 11 gave: a derived type with none is named for itself and in `DefaultNamespace` as a document, a member, the items and `ArrayOfX` name of a collection, an element choice and under `xsi:type`, and a document named for the base is refused. The generator's item names against the runtime library's for every kind of type, through a generated context, the write fast path and reflection. |
| Serializer, scalars | `XmlSerializerScalarTests`, `XmlSerializerEnumTests` | Exact document for every built-in type and back; invalid and empty lexical forms with their messages; content split by comments, CDATA, and references; `xsi:nil` for a null root under every ignore condition; strict floats; enums of every underlying type, with and without `[Flags]`, including values with no name and numbers out of range. |
| Serializer, overloads | `XmlSerializerOverloadTests` | Every source and destination with options, type info, context, and boxed value + type gives the same document or value. Multi-segment sequences split at every byte. DOM sources with inherited namespaces and with XML 1.0 and 1.1 content. Null arguments are named after the public parameter. |
| Serializer, options | `XmlSerializerOptionsTests`, `XmlSerializerReflectionSwitchTests` | Defaults; read-only rule on every setter and both lists; copy constructor; converter lookup order; misconfigured converters; the resolver chain as a view of the resolver; context binding; the reflection switch (runs alone, the switch is process-wide). |
| Serializer, System.Text.Json option rules | `XmlSerializerNullableAnnotationTests`, `XmlSerializerObjectCreationTests`, `XmlSerializerGetterOnlyCollectionTests`, `XmlSerializerIgnoreDirectionTests`, `XmlSerializerUnknownTypeTests`, `XmlSerializerInternalsTests` | `RespectNullableAnnotations`, `PreferredObjectCreationHandling` and `[XmlObjectCreationHandling]`, `XmlIgnoreCondition.WhenWriting` / `WhenReading`, and `UnknownTypeHandling`, each with the rules a probe of System.Text.Json on .NET 11 gave and the exact message of every refusal. The same cases run through a generated context and the reflection resolver in `XmlSerializerGeneratedOptionsTests` and `XmlSerializerGeneratedParityTests`, which require one result from both. |
| Serializer, streams | `XmlSerializerStreamingTests` | Streams that return few bytes per read; `MaxDocumentByteCount` at, under, and over the limit; a bounded pipe written in parts; async sequences wrapped and top level, with declarations, cancellation, early exit, and more data than the writer buffer; async reads that return each value as soon as its bytes arrive, give the same values for every way of cutting the stream up, and return the values before a malformed part; what reaches the destination when a write fails; successive calls with different options; a converter that calls the serializer again. |
| XSD gen | `XmlSerializerXsdGeneratorTests`, `XmlSerializerXsdMappingTests`, `XmlSerializerXsdStructureTests` | AdditionalFiles `.xsd` → POCOs + context + AOT serialize via `Default`; include/import only other AdditionalFiles; XMLESS8000 to XMLESS8102, XMLESS9000, XMLESS9100 and XMLESS9200, each assertion on the whole message. Lives in `CloudNimble.XmlEssentials.Tests.SourceGeneration`. |
| Mapping | (PR 6) | Collections, **dictionary maps**, interleave, `[XmlMixed]`, `ReferenceHandler`. |
| Source-gen | `XmlSerializerGeneratorTests` | `Default` singleton; XMLESS0100, XMLESS1000, XMLESS1100 to XMLESS1102, XMLESS2000, XMLESS2002, XMLESS3000, XMLESS3001 and XMLESS4000; interceptors (`XmlSerializerInterceptorTests`: every input kind, struct `T`, calls with options left alone); generated names and namespaces against the reflection resolver (`XmlSerializerGeneratedNamesTests`). Member order under `PropertiesFirst` and `FieldsFirst`, seeded and at run time, against the reflection resolver (`MemberOrder_IsFollowedByAGeneratedContext_UnderEachSetting_AsTheReflectionResolverFollowsIt` in `XmlSerializerGeneratedOptionsTests`). Lives in `CloudNimble.XmlEssentials.Tests.SourceGeneration`, which also holds `SourceGenerationInternalsTests` for incremental-generator cache equality and the generator's internal helpers. |
| AOT smoke | `XmlAotPublishTests` | `dotnet publish` of `CloudNimble.XmlEssentials.Tests.Aot` for the runtime identifier of the machine (Native AOT; the executable has the platform's name, `.exe` on Windows and no extension elsewhere; no managed DLL and no CoreCLR library, `coreclr.dll`, `libcoreclr.so` or `libcoreclr.dylib`, next to it), then run that executable and assert stdout is exactly the Person document, the Order document, and `XmlEssentials AOT smoke passed.`, each followed by a newline; exit 0; empty stderr. |
| Public API | `CloudNimble_XmlEssentialsPublicApiTests` (generated by Breakdance) | `PublicApi_MatchesBaseline` compares the public surface of `CloudNimble.XmlEssentials` with `Baselines/<tfm>/CloudNimble.XmlEssentials.txt` on each target framework. Regenerated with `dotnet breakdance generate` on each public-surface PR. |
| No BCL XML | `ForbiddenReferencesTests` | The runtime assembly references no BCL XML. The test assembly references exactly `System.Xml.ReaderWriter` and `System.Xml.XDocument`, for the two `FixtureBaselines` generators only: a one-time override the owner granted, which allows no other use of BCL XML in the tests. |
| Coverage | `dotcov check` on each named report | After the suites run, [DotCov.Tool](https://www.nuget.org/packages/DotCov.Tool/) gates each test library's production source. **Tests** is **100% line and 100% branch** on `CloudNimble.XmlEssentials`. **Tests.SourceGeneration** is **100% line and 100% branch** on `CloudNimble.XmlEssentials.SourceGeneration`. **Samples** is **99.5% line and 97.5% branch** on `CloudNimble.XmlEssentials.Samples`. Collection is MTP `Microsoft.Testing.Extensions.CodeCoverage`; the fail gate is `dotcov check` on each named Cobertura file. The gate is a check on the suites above, not a suite: no test is written for it (rule 5). **Not** `coverlet.runsettings`. **Not** `coverage-gate.cs`. **Not** `dotcov check TestResults/` (that merges hosts). |

Fixtures live in `src/CloudNimble.XmlEssentials.Tests/Fixtures` with their sources and licenses in `Fixtures/README.md`. `.gitattributes` marks the folder `-text`: the files are byte-exact inputs.

Do not parse expected XML with `XDocument` in unit tests. Coverage wiring: [packaging](13-repo-and-packaging.md#coverage-fail-gate).

## Where tests run

### Local Windows

From `/src`, with `-c Release` or `-c Debug` on every `dotnet` command:

```bash
dotnet test CloudNimble.XmlEssentials.slnx -c Release
```

That is the inner loop. It does **not** collect coverage. Coverage is a second, explicit pass ([Coverage files and the gate](#coverage-files-and-the-gate)).

### Local WSL

When WSL is available, run the same suite on Linux from a **second clone on the Linux filesystem** (for example `~/src/XmlEssentials`). Do not use `/mnt/d/GitHub/XmlEssentials` or any other drvfs path: it is slow, locks files with Windows, and breaks Native AOT and `obj/` / `bin/`.

From Windows, repeatedly:

```bash
pwsh scripts/test-wsl.ps1
pwsh scripts/test-wsl.ps1 -Coverage
pwsh scripts/test-wsl.ps1 -Filter FullyQualifiedName~XmlAotPublishTests
```

The script clones once to `~/src/XmlEssentials`, rsyncs this working tree (uncommitted files included; `bin/`, `obj/`, `artifacts/`, and `.git` excluded), and runs `scripts/test-wsl.sh` there. From inside that clone:

```bash
bash scripts/test-wsl.sh
bash scripts/test-wsl.sh --coverage
```

A `git worktree add` from a repo that already lives on the Linux filesystem is fine. Sharing `bin/` or `obj/` with the Windows tree is not. `XmlAotPublishTests` publishes for `RuntimeInformation.RuntimeIdentifier` of that WSL instance. `linux-x64` Native AOT is in the SDK (`PublishAot`); it is not a `dotnet workload`. Linking needs the host C toolchain (`clang` and `zlib1g-dev`). `scripts/test-wsl.ps1` installs those packages when they are missing. SDKs 10 and 11 come from `dotnetup`, the same installer CI uses.

### CI: Windows, Linux, and macOS

`pr-validation.yml` and the test half of `build-and-deploy.yml` run three jobs in parallel, `fail-fast: false`:

| Job | Runner | What |
| --- | --- | --- |
| `test` | `windows-latest`, `ubuntu-latest`, `macos-latest` | Full checkout. Restore, build, `dotnet test` for net10.0 and net11.0 with coverage. Native AOT of `Tests.Aot` (inside `XmlAotPublishTests`) and of the CLI sample, each for that runner's RID (`win-x64`, `linux-x64`, `osx-arm64` on current GitHub-hosted `macos-latest`). `dotcov check` on every named report from that job. |
| `pack` / `deploy` | `windows-latest` only | Needs `test` on all three OSes. Packs nupkgs and publishes. |

Each OS job builds from source. Managed IL is portable; this solution is not: the coverage profiler is native, macOS is `osx-arm64` while Windows and Ubuntu CI are x64, and `XmlAotPublishTests` / `XmlPackageTests` / `XmlTrimSafetyTests` walk up from the assembly to `src` and run `dotnet publish` / `dotnet pack` / `dotnet build` against that tree (`XmlTrimSafetyTests` runs in `Tests.SourceGeneration`). Do not build once on Windows and copy binaries to the other images.

Every OS job uploads its test results and named Cobertura files. Only Windows uploads package artifacts.

`macos-latest` is Apple Silicon. AOT paths and executable names come from `RuntimeInformation.RuntimeIdentifier`, not a hardcoded `linux-x64` or `win-x64`.

## Coverage files and the gate

**Host is Microsoft.Testing.Platform.** VSTest DataCollectors do not run. `Microsoft.Testing.Extensions.CodeCoverage` **collects**; it does not fail the build. The fail gate is **DotCov.Tool**, installed as a **repo-local** `dotnet tool` so CI and developers pin the same version (`dotnet tool restore`, then `dotnet dotcov`).

### Named reports

A single `--coverage-output` path forwarded to every MTP host is last-writer-wins. Each test project is invoked separately with SDK-level `--coverage` (the flag on `dotnet test`, not `TestingPlatformCommandLineArguments`). Putting `--coverage` on the host command line makes the profiler publish a file artifact before the `dotnet test` IPC handshake, and the CLI fail-fasts.

`Directory.Build.props` names the files; `scripts/collect-coverage.ps1` runs the six hosts:

```xml
<PropertyGroup Condition="$(IsTestProject) == 'true'">
  <CoverageOutputDirectory>$([MSBuild]::NormalizePath('$(MSBuildThisFileDirectory)', '..', 'artifacts', 'coverage'))</CoverageOutputDirectory>
  <CoverageOutputFile>$([MSBuild]::NormalizePath('$(CoverageOutputDirectory)', '$(MSBuildProjectName)-$(TargetFramework).cobertura.xml'))</CoverageOutputFile>
</PropertyGroup>
```

When a test project has `coverage.settings.xml`, collect passes it as `--coverage-settings`. `Tests` includes only `CloudNimble.XmlEssentials.dll`; `Tests.SourceGeneration` includes only `CloudNimble.XmlEssentials.SourceGeneration.dll`; `Tests.Samples` includes only `CloudNimble.XmlEssentials.Samples.dll`. Do not set `CollectFromChildProcesses` to false in that file: this profiler crashes. Child `dotnet` processes are started through `CoverageChildProcess.Run` in `Tests.Shared`, which strips profiler variables. `Tests.Aot` and `Tests.Shared` set `IsTestProject=false` and do not write a report.

The files land in a **fresh** repo-root `artifacts/coverage/` directory for that run. Names:

```text
CloudNimble.XmlEssentials.Tests-net10.0.cobertura.xml
CloudNimble.XmlEssentials.Tests-net11.0.cobertura.xml
CloudNimble.XmlEssentials.Tests.SourceGeneration-net10.0.cobertura.xml
CloudNimble.XmlEssentials.Tests.SourceGeneration-net11.0.cobertura.xml
CloudNimble.XmlEssentials.Tests.Samples-net10.0.cobertura.xml
CloudNimble.XmlEssentials.Tests.Samples-net11.0.cobertura.xml
```

### Every test library gates its source

After the tests finish, `dotcov check` runs **once per named file**. Never `dotcov check TestResults/` and never `dotcov check artifacts/coverage/`: those search for `**/*cobertura*.xml` and **merge** every match, so one host can cover a hole another host left, leftover GUID reports from an earlier run count, and a Samples file that also contains the runtime at ~81% is mixed into the Tests number.

`NoData` (empty file, nothing measured, exit 3) fails the job. A missing file fails the job. Generated files under `obj/` are excluded at collection (`coverage.settings.xml` `Sources`) and again at the gate (`--exclude-generated`). `--exclude-test-code` is on every check.

| File | Production source | Floor |
| --- | --- | --- |
| `Tests-net10.0`, `Tests-net11.0` | `CloudNimble.XmlEssentials`. net10.0 is 100% of the net10.0-built surface (`#if NET11_0` members are absent from that assembly, not uncovered). | `--min-line 100 --min-branch 100` |
| `Tests.SourceGeneration-net10.0`, `Tests.SourceGeneration-net11.0` | `CloudNimble.XmlEssentials.SourceGeneration`. Generator tests and `SourceGenerationInternalsTests` live in `CloudNimble.XmlEssentials.Tests.SourceGeneration` so the process that runs the generator is the one that instruments it. | `--min-line 100 --min-branch 100` |
| `Tests.Samples-net10.0`, `Tests.Samples-net11.0` | `CloudNimble.XmlEssentials.Samples`. Collection already excludes the runtime (`coverage.settings.xml` `ModulePaths`), so an 81% hit rate on `CloudNimble.XmlEssentials.dll` cannot appear in this file, and Samples hits cannot satisfy the Tests check. See [Why Samples sits at 99.5/97.5](#why-samples-sits-at-995975). | `--min-line 99.5 --min-branch 97.5` |

`Tests.SourceGeneration` runs the generators in-process through `GeneratorTestHost` (`CSharpGeneratorDriver`), so `SourceGeneration.dll` is in the process the profiler instruments. The Tests report does not include the generator; mixing the two assemblies is what dropped the Tests gate when `Equals` / `GetHashCode` on generator specs were uncovered.

### Generator gate status

The `Tests.SourceGeneration` floor is 100/100 and is **met**: `check-coverage.ps1` passes all six reports (2026-11-30, after [decision 100](24-doc-findings-resolution.md): `Tests.SourceGeneration` 100.0% line / 100.0% branch with 595 tests on each TFM; `Tests` 100.0% / 100.0% with 2,809 tests on net11.0 and 2,790 on net10.0; `Samples` 97.8% / 93.2% with 275 and 274 tests. Earlier the same day, after [decision 98](24-doc-findings-resolution.md): `Tests.SourceGeneration` 100.0% line / 100.0% branch with 590 tests on each TFM; `Tests` 100.0% / 100.0% with 2,809 tests on net11.0 and 2,790 on net10.0; `Samples` 97.8% / 93.2% with 275 and 274 tests. Earlier, 2026-11-29, after [decision 94](24-doc-findings-resolution.md): `Tests.SourceGeneration` 100.0% line / 100.0% branch with 565 tests on each TFM; `Tests` 100.0% / 100.0% with 2,761 tests on net11.0 and 2,751 on net10.0; `Samples` 97.8% / 93.2% with 275 and 274 tests. The internals tests that fed the generator input its pipeline never supplies were removed with the code that handled it, as decision 94 lists. Before that, after the generator tests that built inputs no compiler produces were removed and every diagnostic assertion was made to name the whole diagnostic, its location included: `Tests.SourceGeneration` 100.0% line / 100.0% branch on net10.0 and net11.0, 508 tests on each; `Tests` 100.0% / 100.0% with 2,740 tests on net11.0 and 2,730 on net10.0; `Samples` 97.8% / 93.2% with 275 and 274 tests). Removed: a stand-in `System.Private.Xml` whose `XmlIncludeAttribute` could go anywhere, a redeclared `XmlSerializableAttribute<T>` that was not sealed, a walk with no assembly, and tests that read back values they had set on the attributes of the runtime library. The last open arm, the null check after `GetInterceptableLocation` in `SerializerGenerator.TransformInvocation`, was removed: the method returns on entry unless the callee is a member access, and Roslyn returns no location only for a callee that is not a name, a member access or a member binding, so the check after the call could not fire. The measurements before that change follow as the record. Measured 2026-11-29 with `collect-coverage.ps1` unmodified, each report checked with the `dotcov check` arguments of `check-coverage.ps1` (the script stops at the first failing report): 99.9% line / 99.9% branch on net10.0 and net11.0 alike (measured again after the binder came to refuse every pair `MemberPlacementAnalyzer` reports, [decision 89](24-doc-findings-resolution.md): the same, 366 tests on each TFM, and every file but `SerializerGenerator.cs` at 100/100; and again after extension data became a placement and its own placement diagnostic was folded into the one for every pair (XMLESS2003 today), [decision 90](24-doc-findings-resolution.md): the same, 366 tests on each TFM, `Tests` 100/100 with 2,709 tests on net11.0 and 2,699 on net10.0, `Samples` 97.8% / 93.2%; and again after XMLESS2100 moved to `RequiredMemberAnalyzer`, [decision 91](24-doc-findings-resolution.md): the same, 425 tests on each TFM once the analyzers also skipped the members the binder never maps, `RequiredMemberAnalyzer.cs` at 100/100, `Tests` 100/100 with 2,709 and 2,699 tests, `Samples` 97.8% / 93.2%; and again after the branch-only ids were compacted (they are XMLESS2003 and XMLESS2200 to XMLESS2203 today), a required member that is always ignored came to be refused, and XMLESS2100 was made to agree with the binder, [decision 92](24-doc-findings-resolution.md): the same, 478 tests on each TFM and every file but `SerializerGenerator.cs` at 100/100, `Tests` 100/100 with 2,713 tests on net11.0 and 2,703 on net10.0, `Samples` 97.8% / 93.2% with 275 and 274 tests). `Tests` is 100/100 on both TFMs (`XmlWriterCache.ReturnSpare` is now reached by a test of its own, so it no longer depends on two calls racing) and `Samples` 97.8% / 93.2% on both. What was left then was one arm, `SerializerGenerator` (line 212, where `GetInterceptableLocation` returns null), since removed as described above. A symbol with no location of its own is reported at `Location.None` by `SymbolHelpers.LocationOf`, the one place that rule is stated; `UnsupportedTupleElementOfATypeInAReferencedAssembly_ReportsXMLESS1000_WithNoLocation` reaches it with the element of a tuple in a library that is really compiled. `GeneratorTestHost` makes the platform references once for the run; a new set for each test took one test host past 10 GB of resident memory, and the WSL run past the memory of its VM. The closed-type tests run on net10.0 too, with the `IsClosedTypeAttribute` a net10.0 program declares, and show that no closed type is inferred there. The inference paths of the generator are reached on both hosts by `GeneratorTestHost.RunOnNet11`, which compiles against the .NET 11 reference assemblies of the SDK and the net11.0 build of the runtime library (both paths are written into the test assembly by its project file) and inspects the generated source without running it.

### Why Samples sits at 99.5/97.5

The numbered files under `CloudNimble.XmlEssentials.Samples` are the documentation. Each one is copied into the guides. `Tests.Samples` runs those entry points and asserts the exact printed output, or the exact file a sample writes, so a sample that drifts from the page fails the build. The sample text stays the sample text.

A sample that reads takes its input as a parameter, and the tests hand it real documents from `src/CloudNimble.XmlEssentials.Samples/artifacts/`: the good document and each failure artifact (a truncated export, a mismatched end tag, a DTD, a wrong root, a nil document element). A `catch`, a nil check, or an `await foreach` exception path in a sample is reached by the artifact that a real application would meet, never by a test written to reach it. The convention is in [16](16-documentation.md#samples).

The converters sample 35 registers (`MoneyConverter`, `CompactDateConverter`, `GeoPointConverter`, `KebabCaseEnumConverter<T>`) read real artifacts in `AdvancedSampleTests`: a supplier's invoice and the same invoice after the supplier began writing ISO dates, a warehouse list with an unknown `Alt` child and a `Lon` before its `Lat`, and a carrier's status update with a status the application doesn't know. They write the partners' formats back in the same tests: each written document is pinned exactly, and the corrected invoice and the status update are read again by the sample methods that read those formats. `SampleConverterTests` holds them to the rest of the contract the converter guide states: an empty element, a CDATA section with a comment beside it, an attribute and text the converter rejects, and the factory's choice of types.

The remaining uncovered lines and branches, measured 2026-12-08 after the nil artifacts of samples 40, 44 and 46 were added (99.7% line on both TFMs; 98.5% branch on net10.0, 97.9% on net11.0; 292 and 293 tests). The attribute lookups in samples 30 and 43 read `Attributes["Include"]?.Value` and `Attributes["key"]?.Value`; the null side is reached by the artifacts, as in the files they stand for: the project file has a `PackageReference Update=` item and `web.config` starts its settings with `<clear />`:

- In samples 01 to 19, the closing brace of a method that shows a programming error by making the call that throws: `ConfigureOptions.ChangeAfterFirstUse` (13), `Polymorphism.RejectUnknownType` (16), `PreserveReferences.WriteCycleWithoutHandler` (17). Real code doesn't catch these errors, so the samples don't either: the page shows the exception message, and the test asserts the exact type and message. The last statement always throws, so Microsoft coverage records the method's `}` as a sequence point that never runs.
- On net11.0, the compiler-generated dispose path of each `await foreach` has a branch for a thrown object that is not an `Exception`, which C# can't produce: one per loop in `Streaming` (19, three loops) and in `ManageWriterLifetime.Run` (25). The other exception branches are reached by real artifacts (a truncated export, a disconnected request body, an interrupted log).
- Samples 20 to 30 are at 100% line and branch.
- Samples 31 to 46 are at 100% line. The `Write` and `WriteAsAttribute` methods of the sample converters are reached by sample 35 writing documents back in the partners' formats: a corrected supplier invoice, a new site for the logistics system, and a status update for the carrier. The open branches in the samples are the nil side of a `?? throw` where no nil artifact exists for the document type, because a nil document isn't a natural case for that sample and none was added only to reach the branch: `CustomConverters` (35: `Run`, `RegisterOnType`, `UseFactory`, `UseWithSourceGeneration`, `CorrectInvoice`), `GenerateTypesFromXsd.Run` (36), `SupportedTypes.Run` (37), and `SecurityAndThreadSafety.ReadDelivery` (39). Where a nil document is a case the application meets, an artifact reaches the branch: `orders/nil-order.xml`; the documents the BCL `XmlSerializer` writes for a `null` root, which sample 40 migrates (`archive/nil-purchase-order.xml`, `archive/nil-payment.xml`, `archive/nil-shipment-from-database.xml`); a booking the channel manager withdrew (`bookings/nil-reservation.xml`); the XML counterpart of STJ's `null` item in sample 44 (`catalog/nil-catalog-item.xml`); and the `null` body an API sends for "no result" in sample 46 (`shipping/delivery-null.json`). `Deserialize<T>` returns `T?` by decision (2026-12-07), so the `?? throw` is the right code and stays. A document element marked `xsi:nil="true"` is a well-formed document that reads as `null`, as the JSON `null` does in `JsonSerializer.Deserialize<TValue>`, which returns `TValue?` for that reason. For a value type `T?` is `T`, so the annotation adds `?` only where `null` can come back. A caller's annotation can't decide instead: `Deserialize<Invoice>` and `Deserialize<Invoice?>` are the same method at run time, which is also why `RespectNullableAnnotations` does not check the document root.
- `DateRange` (the model of sample 11) has a second constructor, `DateRange(DateOnly start, int days)`, that the page shows beside the `[XmlConstructor]` one so that the choice is visible. Nothing calls it.

The Samples floor is **99.5% line and 97.5% branch** (raised 2026-12-09 from 97.5/93), just under the measurement above, so a sample change that leaves code unreached fails the gate.

### Commands (from `/src`)

Collect (fresh repo-root `artifacts/coverage`):

```bash
pwsh ../scripts/collect-coverage.ps1
```

Gate each file. CI and a developer who collected coverage run `pwsh ../scripts/check-coverage.ps1`, which restores DotCov.Tool and checks all six:

```bash
dotnet tool restore
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests-net10.0.cobertura.xml --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests-net11.0.cobertura.xml --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests.SourceGeneration-net10.0.cobertura.xml --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests.SourceGeneration-net11.0.cobertura.xml --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests.Samples-net10.0.cobertura.xml --min-line 99.5 --min-branch 97.5 --exclude-test-code --exclude-generated
dotnet dotcov check ../artifacts/coverage/CloudNimble.XmlEssentials.Tests.Samples-net11.0.cobertura.xml --min-line 99.5 --min-branch 97.5 --exclude-test-code --exclude-generated
```

Each named file already contains only that suite's production assemblies. Report the rates `dotcov` prints. Do not infer coverage from the tests passing.

The same six checks run on Windows, Linux, and macOS CI. Each job gates **its** files. Do not merge Cobertura across operating systems.

`coverage-gate.cs` is retired. It averaged class `line-rate` values, took one shared output path, and used `System.Xml` in a script. `dotcov check` counts each source line once, names uncovered ranges, and is the fail gate.

## Known gaps

- Of the 2,586 cases in the W3C suite (`xmlts20130923`, 21 manifests), the nine manifests read here list 1,846, and 283 run. Almost all the rest need a DTD, which this library rejects by design; the suite cannot say whether the content after the DTD would have been handled correctly.
- `RealDocumentBenchmarks` covers four real documents; every row is under BCL. A drain allocates nothing when the reader is given a scratch buffer, and 80 B to 7 KB per reader when it is not ([optimization](23-optimization.md)). The writer is only driven through `WriteTo` there: no public UTF-8 overload writes a prefixed attribute, so a reader-to-writer copy bench cannot be written against the public surface.

---

[Index](README.md) · [Previous: Repo and packaging](13-repo-and-packaging.md) · [Next: Benchmarks](15-benchmarks.md)
