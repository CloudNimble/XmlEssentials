# Repo and packaging

Part of the [XmlEssentials spec](README.md).

Follow `D:\GitHub\ClaudeEssentials`, with the **required** differences below. Do not copy IVT/`IsPrimaryProject` blindly.

```
D:\GitHub\XmlEssentials\
  .config\dotnet-tools.json        # pinned DotCov.Tool (coverage fail gate; restore walks up from /src)
  LICENSE
  README.md
  scripts\collect-coverage.ps1     # SDK --coverage per test project into named Cobertura files
  scripts\check-coverage.ps1       # dotcov check on each named Cobertura file
  scripts\test-wsl.ps1             # from Windows: sync to a Linux-FS clone and run tests
  scripts\test-wsl.sh              # inside WSL: dotnet test / coverage on that clone
  spec\
    README.md
    00-overview.md … 23-optimization.md
  src\
    Directory.Build.props
    Directory.Build.targets
    global.json                    # SDK 11.0.x, test.runner: Microsoft.Testing.Platform
    .editorconfig
    CloudNimble.XmlEssentials.slnx
    CloudNimble.XmlEssentials\
    CloudNimble.XmlEssentials.SourceGeneration\
    CloudNimble.XmlEssentials.Tests\
      coverage.settings.xml        # instrument runtime
    CloudNimble.XmlEssentials.Tests.SourceGeneration\
      coverage.settings.xml        # instrument SourceGeneration.dll
    CloudNimble.XmlEssentials.Tests.Samples\
      coverage.settings.xml        # instrument Samples.dll only
    CloudNimble.XmlEssentials.Tests.Shared\  # helpers used by more than one test library; IsTestProject=false
    CloudNimble.XmlEssentials.Performance\
    CloudNimble.XmlEssentials.Docs\
    CloudNimble.XmlEssentials.Samples\
```

Canonical tree is already `CloudNimble.XmlEssentials.*`. Namespace stays `CloudNimble.Text.Xml`.

## Directory.Build.props (contract)

```xml
<PackageId>$(MSBuildProjectName.Replace('CloudNimble.', ''))</PackageId>
<Product>XmlEssentials</Product>
<Authors>CloudNimble, Inc.</Authors>
<Company>CloudNimble, Inc.</Company>
<Copyright>Copyright © 2026 CloudNimble, Inc. All rights reserved.</Copyright>
<PackageLicenseExpression>MIT</PackageLicenseExpression>
<PackageProjectUrl>https://github.com/CloudNimble/XmlEssentials</PackageProjectUrl>
<RepositoryUrl>https://github.com/CloudNimble/XmlEssentials.git</RepositoryUrl>
<PackageTags>xml;serializer;aot;utf8;source-generator;cloudnimble;xmlessentials</PackageTags>
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<StandardTestTfms>net11.0;net10.0</StandardTestTfms>
```

Do **not** set `PackageIcon` / `PackageIconUrl`. Do **not** invent a docs hostname for `PackageProjectUrl`; the GitHub repo URL is sufficient. Docs pages that need a site URL use `(docs site TBD)`.

Project-kind flags (set before `IsPrimaryProject`):

```xml
<IsDocumentationProject Condition="$(MSBuildProjectName.EndsWith('.Docs'))">true</IsDocumentationProject>
<IsBenchmarkProject Condition="$(MSBuildProjectName.EndsWith('.Performance'))">true</IsBenchmarkProject>
<IsTestSupportProject Condition="$(MSBuildProjectName.EndsWith('.Tests.Shared'))">true</IsTestSupportProject>
<IsTestProject Condition="$(MSBuildProjectName.Contains('.Tests')) And '$(IsTestSupportProject)' != 'true'">true</IsTestProject>
<IsSourceGeneratorProject Condition="$(MSBuildProjectName.EndsWith('.SourceGeneration')) And '$(IsTestProject)' != 'true'">true</IsSourceGeneratorProject>
<IsSampleProject Condition="$(MSBuildProjectName.Contains('.Samples'))">true</IsSampleProject>
<IsPrimaryProject Condition="'$(IsSourceGeneratorProject)' != 'true' And '$(IsDocumentationProject)' != 'true' And '$(IsBenchmarkProject)' != 'true' And '$(IsTestProject)' != 'true' And '$(IsSampleProject)' != 'true' And '$(IsTestSupportProject)' != 'true'">true</IsPrimaryProject>
```

Also:

- `IncludeSymbols=true`, `snupkg`, `PublishRepositoryUrl`, SHA256 checksums.
- Primary projects: `GenerateDocumentationFile`, `GeneratePackageOnBuild`.
- `DocumentationFile` in **Directory.Build.targets**.
- Tests: `EnableMSTestRunner`, `MSTest` 4.*, `FluentAssertions` 6.*, `Microsoft.Testing.Extensions.CodeCoverage` (MTP coverage). Named files are `$(MSBuildProjectName)-$(TargetFramework).cobertura.xml` under repo-root `artifacts/coverage/`, written by `scripts/collect-coverage.ps1` (SDK `--coverage` per test project). `Parallelize` method-level. `CloudNimble.XmlEssentials.Tests.Shared` is `IsTestProject=false` and is not a host: `TestSrc.Find` and `CoverageChildProcess.Run` are the helpers more than one test library needs. Models stay where they are compiled: generator tests feed types as source snippets; `Tests.Aot` and Samples each own `Person`; the Tests POCOs are the runtime suite's types.
- **IVT** via `MSBuildProjectName.Replace('CloudNimble.XmlEssentials', 'CloudNimble.XmlEssentials.Tests')` on every project that is not docs, tests, samples, or benchmarks (EasyAF / ClaudeEssentials trick). The runtime assembly friends `CloudNimble.XmlEssentials.Tests`. The generator assembly friends `CloudNimble.XmlEssentials.Tests.SourceGeneration`. Assemblies are unsigned, so the friend name has no public key. `IsSourceGeneratorProject` is `EndsWith('.SourceGeneration')` and not a test project, so `Tests.SourceGeneration` is not treated as the generator.
- Runtime: `IsAotCompatible` / `EnableTrimAnalyzer`, `Nullable`/`ImplicitUsings` enable.
- Generator: `IsPackable=false` (redundant if not primary).
- Docs: `IsDocumentationProject=true`.
- CS1591: `NoWarn` on empty projects; **removed for the runtime library in PR 2**.
- **Zero** `PackageReference` to `System.Xml*`.

`global.json` (match ClaudeEssentials):

```json
{
  "sdk": { "version": "11.0.100", "rollForward": "latestPatch", "allowPrerelease": false },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

## Coverage fail gate

**Host is Microsoft.Testing.Platform.** VSTest DataCollectors (`coverlet.collector` `friendlyName="XPlat Code Coverage"`, `--settings coverlet.runsettings`) **do not run** under MTP. The test projects do not reference `coverlet.collector`. Do not claim they fail the build.

**Collection:** `Microsoft.Testing.Extensions.CodeCoverage` on each test project. Named files via `scripts/collect-coverage.ps1`. See [testing](14-testing.md#coverage-files-and-the-gate).

**Fail gate:** repo-local **DotCov.Tool**. After tests, `dotnet dotcov check` on **each** named Cobertura file (`--exclude-test-code --exclude-generated`). Tests is `--min-line 100 --min-branch 100`. Samples is `--min-line 99.5 --min-branch 97.5`. Do **not** `dotcov check` a directory of reports (that merges hosts). `NoData` fails. `coverage-gate.cs` is retired.

CI runs that collect-and-check on Windows, Linux, and macOS in parallel; only Windows packs nupkgs. Commands: [testing](14-testing.md#commands-from-src). Version stamps, NuGet Trusted Publishing, and GitHub releases: [`.github/RELEASE.md`](../.github/RELEASE.md).

Do **not** check in `coverlet.runsettings` as the CI gate. Do **not** set coverlet.msbuild `<Threshold>` properties. Do **not** pass one `--coverage-output` path to a solution-wide `dotnet test`.

## Breakdance

```xml
<PackageReference Include="Breakdance.Assemblies" Version="10.*-*" />
```

`src/Directory.Build.props` gives every test project this reference. NuGet id is **`Breakdance.Assemblies`**, not `CloudNimble.Breakdance.Assemblies`. Assembly namespace remains `CloudNimble.Breakdance.Assemblies`. The version floats over the 10.0 previews (10.0.0-preview.1 today).

The public API baseline is opted into on the reference, in `CloudNimble.XmlEssentials.Tests.csproj`:

```xml
<ProjectReference Include="..\CloudNimble.XmlEssentials\CloudNimble.XmlEssentials.csproj" BreakdancePublicApi="Assembly" />
```

Breakdance writes `src/CloudNimble.XmlEssentials.Tests/Baselines/<tfm>/CloudNimble.XmlEssentials.txt` for net10.0 and net11.0 (the compiler produces the report from metadata, in C# declaration syntax) and generates `CloudNimble_XmlEssentialsPublicApiTests.PublicApi_MatchesBaseline`, which runs on both. Regenerate from `/src` with `dotnet breakdance generate` and check the baselines in **in the same PR** that changes the public surface.

## slnx folders

`/Core/`, `/Docs/`, `/Spec/`, `/Samples/`, `/Solution Items/`, `/Tests/`, `/Benchmarks/`. The `/Spec/` folder lists every file under `../spec/`.

## Runtime csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net11.0;net10.0</TargetFrameworks>
    <IsAotCompatible>true</IsAotCompatible>
    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
    <PackageId>XmlEssentials</PackageId>
    <Description>UTF-8 XML reader, writer, DOM, and AOT-safe serializer with a System.Text.Json-shaped API. Zero System.Xml dependency.</Description>
    <RootNamespace>CloudNimble.Text.Xml</RootNamespace>
    <AssemblyName>CloudNimble.XmlEssentials</AssemblyName>
  </PropertyGroup>
</Project>
```

Generator pack `ItemGroup`: [source generation](10-source-generation.md#nupkg-layout).

## Forbidden references (CI test)

**Source of truth:** `Assembly.GetReferencedAssemblies()` on `CloudNimble.XmlEssentials.dll` — no name starts with `System.Xml` and no `System.Private.Xml`. On net10/net11, `System.Xml.Serialization` is **framework**, not a PackageReference. Ban `using System.Xml` in the runtime library and unit tests. BCL XML is allowed **only** in `CloudNimble.XmlEssentials.Performance`, an optional `CloudNimble.XmlEssentials.Tests.Migration` project, and the source generator, which reads `.xsd` files with `System.Xml.Linq` at compile time because Roslyn requires `netstandard2.0` and the library's reader cannot target it ([XSD generation](11-xsd-source-generation.md#aot)). The generator runs in the compiler and is not referenced by a consuming app, so the shipped runtime still references no BCL XML.

---

[Index](README.md) · [Previous: AOT and trimming](12-aot-and-trimming.md) · [Next: Testing](14-testing.md)
