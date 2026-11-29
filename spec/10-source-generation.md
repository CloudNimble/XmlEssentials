# Source generation

Part of the [XmlEssentials spec](README.md).

Context types and `[XmlSerializable]` / `[XmlSourceGenerationOptions]` signatures: [XmlSerializer](07-api-serializer.md#type-info--context).

## Serialization vs Metadata (STJ terms)

STJ’s source generator has two modes (`JsonSourceGenerationMode`), and XmlEssentials uses the same split (`XmlSourceGenerationMode`) with the same behaviour. The generator emits **metadata**; the one runtime engine reads and writes from it. The design and the public API are in [single engine: generated metadata](25-single-engine-metadata.md).

| Mode | What the generator emits | Behaviour |
| --- | --- | --- |
| **Metadata** | For every listed and reached object type, an `XmlObjectInfoValues<T>` and one `XmlPropertyInfoValues<TDeclaring, TValue>` per member: getter and setter delegates, the member's attributes as instances, the constructor's parameters and a delegate that calls it. No reflection. | The runtime engine reads and writes, with every option and feature the reflection resolver has. Native AOT-safe. |
| **Serialization** | A write-only fast path that calls `Utf8XmlWriter` directly. | Writes when the options are the ones it was compiled for. Otherwise, and on every read, `InvalidOperationException`: "The type info for 'T' was generated in XmlSourceGenerationMode.Serialization, which provides no property metadata. It can only write a type that has a write fast path, with the options it was compiled for. Use XmlSourceGenerationMode.Default or XmlSourceGenerationMode.Metadata." |
| **Default** | `Metadata | Serialization`: both. | The fast path writes when the options allow it, and the engine does everything else. Nothing is refused. |

The mode on `[XmlSerializable<T>]` overrides the context's mode for that type. There is no generated read code: reading is the engine's, as in System.Text.Json.

Both modes ship ([K41](01-identity-and-decisions.md#key-decisions)). Interceptors ([K42](01-identity-and-decisions.md#key-decisions)): when a context is in the compilation, intercept `XmlSerializer.Serialize<T>(value)` and `Deserialize<T>(input)` calls that pass no options argument and rewrite them to the type-info overload with `Context.Default.T`. The interceptor takes its parameter type, `ref` kind and return type from the intercepted overload, so every input kind (string, character span, UTF-8 span, sequence, stream, `ref Utf8XmlReader`, `XmlDocument`, `XmlElement`, `XmlNode`) and a value-type `T` compile. A call that passes options, even `null`, is not intercepted. The document element of a generated type info follows the same rule as the reflection resolver (`[XmlRoot]` name and namespace, else the type name under the naming policy and `DefaultNamespace`), because the same binder creates it.

## Project

- Path: `src/CloudNimble.XmlEssentials.SourceGeneration/`
- TFM: `netstandard2.0` (Roslyn host compatibility).
- `IsPackable=false`. Packed **inside** `XmlEssentials`.
- `IsSourceGeneratorProject=true` (must be excluded from `IsPrimaryProject` so props do not `GeneratePackageOnBuild` as `XmlEssentials.SourceGeneration`).
- Incremental `IIncrementalGenerator`.
- `IsRoslynComponent=true`.
- `Microsoft.CodeAnalysis.CSharp` 4.* (Roslyn 4.14+ for net10/net11 SDK).
- No dependency on the runtime assembly at generator compile time if that creates a cycle; share **contracts via well-known type names** (the generator emits code that references `CloudNimble.Text.Xml.*`). Optional `CloudNimble.XmlEssentials.SourceGeneration.csproj` `ProjectReference` to the runtime with `ReferenceOutputAssembly=false` is **not** required.

## Nupkg layout

```
XmlEssentials.{version}.nupkg
  lib/net10.0/CloudNimble.XmlEssentials.dll
  lib/net10.0/CloudNimble.XmlEssentials.xml
  lib/net11.0/CloudNimble.XmlEssentials.dll
  lib/net11.0/CloudNimble.XmlEssentials.xml
  analyzers/dotnet/cs/CloudNimble.XmlEssentials.SourceGeneration.dll
  README.md
  LICENSE
```

No package icon. The package is **not** a developmentDependency. Consumers get the library + the analyzer automatically. `PrivateAssets` is not required (STJ-style same-package generator).

Primary library csproj:

```xml
<ItemGroup>
  <ProjectReference Include="..\CloudNimble.XmlEssentials.SourceGeneration\CloudNimble.XmlEssentials.SourceGeneration.csproj"
                    ReferenceOutputAssembly="false" />
</ItemGroup>
<ItemGroup>
  <None Include="..\CloudNimble.XmlEssentials.SourceGeneration\bin\$(Configuration)\netstandard2.0\CloudNimble.XmlEssentials.SourceGeneration.dll"
        Pack="true"
        PackagePath="analyzers/dotnet/cs"
        Visible="false" />
</ItemGroup>
```

**The generator is in the package once, in `analyzers/dotnet/cs`** (2026-11-25). It was also packed into `analyzers/dotnet/roslyn4.14/cs`. The SDK loads the copy in the unversioned folder as well as the one in the versioned folder, so every context was generated twice and an application that declared one did not build (CS0102, CS0111, CS8646). No project here saw it, because each references the generator as a project. `XmlPackageTests` packs the library and builds and runs an application that has only the package.

**No reference to the generator sets its target framework** (2026-11-25). The generator has one, and `SetTargetFramework` on a reference made MSBuild build it a second time beside the solution's own build of it; the two wrote the same file (CS2012).

## Generator behavior

1. Find partial classes inheriting `XmlSerializerContext` with `[XmlSerializable<T>]`.
2. Walk T's closure (properties, fields, collection elements, derived types, constructor params).
3. Emit `public static TContext Default { get; }` and `XmlTypeInfo<T>` properties (`Default.Person`).
4. For every object type, emit its metadata (`XmlObjectInfoValues<T>` handed to `XmlMetadataServices.CreateObjectInfo`). In **Default** and **Serialization** mode, also emit the write fast path for each type that can have one, as the `SerializeHandler` of that metadata. No generated code reads XML.
5. Diagnostics (not warnings-as-silent-skip):
   - XMLESS001: type not partial / not inheriting context
   - XMLESS002: truly unsupported types (open generics that cannot close, `IntPtr`, pointers). **Do not fire** on `Dictionary<,>` maps, `[XmlMixed]`, `[XmlExtensionData]` bags, or `IAsyncEnumerable` at the `SerializeAsyncEnumerable` entry point.
   - XMLESS003: attribute mapping on complex type
   - XMLESS004: multiple `[XmlText]`
   - XMLESS005: ambiguous constructors (two marked `[XmlConstructor]`, or, with none marked, more than one public constructor with parameters and no public parameterless one)
   - Constructor choice follows the reflection resolver: the marked constructor, else the public parameterless one (a struct is created as its default), else the one public constructor with parameters, as in System.Text.Json ([decision 81](24-doc-findings-resolution.md)). A constructor that is not accessible from the context is called through `[UnsafeAccessor]`. XMLESS002 is also reported when no constructor can be used: a parameter no member fills has no default, or a class has no parameterless constructor and none that binds.
   - XMLESS015: a text member (`[XmlText]`, `[XmlCData]`) whose type is not a single value and has no `[XmlConverter]`.
   - XMLESS017: a required member (the `required` modifier on a property or a field, or `[XmlRequired]`) is marked `[XmlIgnore]` (`Always`) or `[XmlIgnore(Condition = WhenReading)]`, so it would never be read. The binder refuses both with one `InvalidOperationException` that names the condition ("The member 'M' on type 'T' is required, and its ignore condition is XmlIgnoreCondition.{Always|WhenReading}, so it would never be read."), through reflection and through a generated context, to write and to read ([decision 92](24-doc-findings-resolution.md)). `Always` is refused in `XmlObjectBinder.CreateModels` before any member is bound, the first such member in declaration order (base types first), unless a member of a derived type that is not ignored has its name and takes its place (an override or a `new` member; an ignored override stands for the property it overrides); a constructor parameter of the member's name is given its default, and `[SetsRequiredMembers]` changes nothing. `WhenReading` is refused as the member is bound, last, unless a constructor parameter fills it. The other conditions still read the member and are allowed. `RequiredMemberAnalyzer`, a `DiagnosticAnalyzer` in the same assembly, reports it for every property of every type the binder binds as an object, whether or not a context lists it, for a member the binder refuses that way under the default options, and for no member that is read under some options. It skips a type the binder never binds as an object (a collection, a dictionary, a single value, a type with `[XmlConverter]`, an abstract class or interface that declares no derived types and does not ask for them to be inferred). The members of base types count as the binder takes them (an ignored override hides the property it overrides; a member of a derived type with the same C# name and XML name replaces one of its base type), and the diagnostic is on the type and names the member through it (`Derived.Name` on `Derived`, and `Base.Name` on `Base`). It looks only at a property the binder takes (`SymbolHelpers.CandidateMemberType`, below). `Always` is reported whatever else is true of the member. `WhenReading` is not reported for extension data, a member of a type that cannot be serialized, a type a property of which the binder refuses first for its own attributes (two placements, a complex type as an attribute or text, `[XmlMixed]` on something other than a collection of `XmlMixedContentItem`, an `IsNullable` that XMLESS019 or XMLESS022 reports), a type whose bound members the binder refuses first (more than one member of extension data, two text members, two of mixed content, mixed content or text beside elements), or a type whose constructor the binder refuses first (ambiguous, or a parameter with no default that matches no member). The other refusals of a type that come before it, two members with one XML name, more than one untyped `[XmlElement]` or `[XmlArrayItem]` on a member, and extension data of the wrong type among them, are not looked at. The constructor is chosen as the binder chooses it (`TypeGraphWalker.ChooseConstructor`), and each parameter fills one member as `XmlObjectBinder.FindConstructorMember` finds it: the first, in write order (attributes, text, elements, then by order and declaration), whose C# name or XML name is the parameter's, and else the first whose name is the parameter's without regard to case. A parameter that matches no member could match one under a naming policy, which the analyzer cannot see, so a member whose XML name a policy makes is then not reported. A field is bound only under `IncludeFields`, which is off by default, so the analyzer never reports a field; the generator reports XMLESS017 for a required field of a type a context binds with `IncludeFields`: always for `Always`, and for `WhenReading` when no constructor parameter fills it and the generator reports nothing else about the type (`IgnoreConditions_OnARequiredField_AreReportedByTheGenerator_WhenTheContextIncludesFields`). The shapes are pinned against the serializer by `RequiredMembersNeverRead_AreRefusedByTheBinder_AsTheAnalyzerReportsThem` and `IgnoreConditions_OnARequiredMember_AreTreatedAlike_ByTheContextAndByReflection`.
   - XMLESS019 to XMLESS022: an `XmlElementAttribute.IsNullable` that cannot count. `NillableAnnotationAnalyzer`, a `DiagnosticAnalyzer` in the same assembly, owns them and reports them for every property and field, so a type used only through reflection is checked too; the generators do not report them ([09](09-object-mapping.md#null-empty-and-nillable)). On a member the binder never maps (below), an `IsNullable` is only XMLESS020, "the member is never read or written", whatever else the member has. On a member the binder refuses for its placements (XMLESS023, `MemberPlacementAnalyzer.IsRefused`, the same rule, not a copy) nothing is reported, because the binder never reads its `IsNullable`. `IsNullable` is on `XmlElementAttribute` only, so an attribute or text member that sets it is always such a member.
   - Which members the binder maps is one rule for the three analyzers (`SymbolHelpers.CandidateMemberType` and `SymbolHelpers.IsMapped`), the rule `XmlObjectBinder.TryCreateModel` turns a member away by before anything else about the member (only the refusal of a required member that is always ignored comes first, above) and `TypeGraphWalker.TryBindMember` binds by: an instance property with a getter and no parameters, or an instance field that is not a constant, whose getter or field is public or that is `[XmlInclude]`, and that is not `[XmlIgnore]` with `Always` (a bare `[XmlIgnore]` is `Always`; every other condition maps the member). A field is taken only under `IncludeFields`, which an analyzer cannot see, so the placement and nillable analyzers take every field. XMLESS023 is not reported on a member that is not mapped, and the nillable analyzer reports only XMLESS020 on one; XMLESS017 takes the candidates whatever their ignore condition, which is what it is about.
   - XMLESS023 (error): the attributes of a member put it in two places in the document. `MemberPlacementAnalyzer` owns them, for every property and field the binder maps (above; one it never maps is turned away before its placements are looked at, so it is not reported), and reads only the attributes declared on the member, as the binder does. Each attribute that says where a member goes has a placement, in the order the binder looks at them: `[XmlExtensionData]`, `[XmlMixed]`, `[XmlText]`/`[XmlCData]`, `[XmlAttribute]`, `[XmlElement]`/`[XmlElement<T>]`, `[XmlArray]`, `[XmlArrayItem]`/`[XmlArrayItem<T>]`. Two attributes of different placements are XMLESS023, one diagnostic for each pair, except that `[XmlArrayItem]` goes with `[XmlElement]` and with `[XmlArray]`. The binder refuses every such pair (`NotSupportedException`, "Member 'T.M' is mapped as both {first} and {second}.") when the type is first used, which is the same through reflection, generated metadata and the write fast path (the context binds the type before it writes; [decision 89](24-doc-findings-resolution.md)). The message, one descriptor for every pair: "'{0}' has both [{1}] and [{2}], which cannot be used together, and the serializer refuses the type when it is first used; keep [{1}] or [{2}]". That includes `[XmlExtensionData]` with any other placement, `[XmlArrayItem]` among them, which the binder checks before it maps the member as extension data ([decision 90](24-doc-findings-resolution.md)), and `[XmlArray]` with `[XmlElement]` or `[XmlElement<T>]`, refused whether or not the member is a collection, as `System.Xml.Serialization` does ([decision 88](24-doc-findings-resolution.md)). A member with three placements gets a diagnostic for each pair, in the order above, and the first names the two the binder's exception names. The generator does nothing of its own for such a member: the analyzer fails the build, and a context whose diagnostic is suppressed refuses the type through the same binder before it writes or reads (`ArrayWithAnElement_IsRefused_OnWriteAndRead_AsTheReflectionResolverRefusesIt`, `ConflictingPlacements_AreRefused_OnWriteAndRead_AsTheReflectionResolverRefusesThem`).
   - XMLESS006: invalid XML name after policy
   - XMLESS007: `System.Xml.Serialization.XmlIncludeAttribute` present on this type graph (class or member). Message: use `[XmlDerivedType]`. Also diagnose our `[XmlInclude]` applied to a **type** (invalid target). Looking at BCL `XmlIncludeAttribute` on the **consumer** compilation is allowed and required; the runtime library still has zero BCL XML references.
   - XMLESS008, XMLESS009, XMLESS014 and XMLESS016 are retired and their numbers are not reused. They reported derived types, a converter on a member, mixed content and populating as things generated code could not do. The runtime engine does all four from the metadata.
   - The ids from XMLESS019 never shipped to `main`, and are contiguous: XMLESS019 to XMLESS023 ([decision 92](24-doc-findings-resolution.md) compacted them).

`[XmlSourceGenerationOptions]` is a **default seed**; context ctor `XmlSerializerOptions` win. `GenerationMode` chooses what is generated, and every other property of the attribute is copied to the options of `Default`. `IgnoreReadOnlyFields` and `IgnoreReadOnlyProperties` turn the write fast path off, because it writes every member it was compiled with; the context then writes from the metadata. Where a discriminator is written is not an option: it is set on the type, with `[XmlPolymorphic]` ([07](07-api-serializer.md#type-info--context)).

**A generated context gives the result the reflection resolver gives, for every option.** The options are applied when the type info is created, by the same binder, so nothing is compiled in and nothing is refused. `XmlSerializerGeneratedParityTests` and `XmlSerializerGeneratedOptionsTests` run each case through a generated context and through the reflection resolver and require one result.

**The write fast path is used only when it would write what the engine writes.** `XmlMetadataServices.CanUseSerializeHandler` decides when the type info is created:

- The options' element and attribute naming policies, `DefaultPropertyMapping`, `DefaultCollectionMapping` and `IncludeFields` equal what the context was compiled with. `IgnoreReadOnlyProperties` and `IgnoreReadOnlyFields` are off. `DefaultIgnoreCondition` is not `WhenWritingNullReference`, and `CharHandling`, `UtcOffsetHandling` and `MemberOrder` have their default values. There is no `ReferenceHandler`. The options hold no converter for the type or for a scalar type the fast path writes directly.
- A type gets no fast path, and is written from the metadata, when it or one of its members declares derived types (or a member's type or item type does), a member has `[XmlConverter]`, holds a choice of elements (more than one `[XmlElement<T>]` or `[XmlArrayItem<T>]`) or is put in no namespace (`Namespace = ""`), it has mixed content or extension data, a member is not accessible from the context, or two members in its hierarchy have the same C# name. `TypeGraphWalker.FastPathBlocked` records this. There is no diagnostic: the type works.
- In `Serialization` mode such a type has neither a fast path nor metadata, so it can be neither written nor read, as in System.Text.Json (probed). The message says what a serialization-only type info can do.
- The fast path reads `DefaultIgnoreCondition` (and `[XmlIgnore(Condition = …)]`), `NumberHandling` and `RespectNullableAnnotations` from the options as it runs.

**Members of the same name** in a type and its base types follow System.Text.Json's rules, in `XmlObjectBinder.CreateModels`, for both resolvers ([object mapping](09-object-mapping.md#members-of-the-same-name)).

**A context answers for the types it lists, the types it reaches, and types whose converter exists already.** The walker lists every type reachable from a listed type, through members (inherited ones too), collections and dictionaries at any depth: object types get generated metadata, and collections, dictionaries, enumerations and nullable values get an entry that creates their type info with every type argument named (`XmlMetadataServices.CreateCollectionInfo`, `CreateArrayInfo`, `CreateDictionaryInfo`, `CreateEnumInfo`, `CreateNullableInfo`). Types whose converter exists already are the built-in scalars and their nullable forms, the XML values, `object`, and a type the caller supplied a converter for; `XmlMetadataServices.GetBuiltInTypeInfo` answers for those. For any other type `GetTypeInfo` returns null, so the next resolver in `TypeInfoResolverChain` is asked and a type nobody lists is `NotSupportedException`. That includes a collection, a dictionary or an enumeration that no listed type uses: list it on the context, as an array type can be too. A context never maps members through reflection and never closes a generic type at run time, which Native AOT cannot do for a value-type argument; `XmlAotPublishTests` proves it for a dictionary, a queue, a set, an immutable array, an array, a collection with no setter that is marked to be populated, an `XmlElement` and an `object` member. The metadata of a collection member names its item type (`XmlMetadataServices.CreateCollectionPropertyInfo`, `CreateArrayPropertyInfo`), so the runtime library creates the collection the reflection resolver creates.

XSD files as `AdditionalFiles` are a **second generator class in this same analyzer DLL**. They emit POCOs + context + metadata and the write fast path via shared emit APIs — they do **not** depend on seeing another generator’s output in the same compilation. Details: [11](11-xsd-source-generation.md).

## Pipeline

```mermaid
flowchart LR
  xsd["AdditionalFiles *.xsd"] --> xsdgen[XsdGenerator]
  xsdgen --> pocos[Generated POCOs + context]
  src[Consumer POCOs + partial context] --> sergen[SerializerGenerator]
  pocos --> emit[Shared emit APIs]
  sergen --> emit
  emit --> dll[Consumer assembly]
  dll --> aot[Native AOT publish]
```

## Generator model

The transforms read symbols and produce specs; the emitters write code from the specs. A fact is found once, where the symbol or the schema says it, and is kept as a typed value: nothing is flattened into a string or a number and recovered later by parsing.

- **Enumerations.** What a type is (`TypeSpecKind`), its generation mode (`GenerationMode`), a member's ignore condition (`MemberIgnoreCondition`, with `FromOptions` for a member with no `[XmlIgnore]`), and the option enumerations the generator branches on (`KnownNamingPolicy`, `PropertyMapping`, `CollectionMapping`) are internal enumerations with the runtime library's values; the generator cannot reference the library. An option that is only passed through into the seed (`EnumHandling`, `XmlVersion`, ...) stays a number, and is written when it is not `OptionsSpec.RuntimeDefault`. The attribute argument names are the constants of `AttributeArgumentNames`, and `OptionsSpec` is filled by name.
- **Types of members.** A member's type and its item type are a `TypeRef`: the declared name, whether it is the nullable form of a value type, and its `ScalarKind`. The walker takes them from the symbol (`TypeRef.Of`), the XSD generator from the schema (`TypeRef.FromName`). No name is tested or trimmed for a `?`.
- **Known symbols.** Every type and attribute the generator compares a symbol with is resolved once per compilation into `KnownSymbols` (`GetTypeByMetadataName`; `SpecialType` for `IEnumerable<T>` and `Nullable<T>`), from the metadata names at the top of `SymbolHelpers`, and compared with `SymbolEqualityComparer.Default` on the definition. The nullable-state attributes (`[AllowNull]` and the others) are matched as reflection matches them: every type of that name the compilation sees. `KnownSymbols` is made inside a transform or an analyzer callback from that callback's compilation, held by a `ConditionalWeakTable` for the life of the compilation, and never flows into a pipeline value. A compilation that does not reference the runtime library has none of the library's types: nothing equals a missing one, so no attribute of the library is found and nothing is generated, which is what happened before by name.
- **How type info is created.** A `TypeSpec` says how its type info is made: from the `ObjectMetadata` of an object type, or by the `TypeInfoFactory` it names (built-in, enumeration, collection, array, dictionary, nullable) with its type arguments in `FactoryArguments`. `ContextEmitter` writes the call and the shape registration from those facts.
- **Metadata built early.** `MetadataBuilder` needs symbols, so it builds the metadata of an object type in the transform, as an `ObjectMetadata`: the lines of the method body (built with `CodeLines`, with no line breaks, at the body's column), the index of the slot the write fast path goes in, the accessor declarations, and whether the body calls the `__Property` helper. The emitter writes each line once at its indent and puts the handler in its slot; nothing is split, searched or replaced.
- **Records.** `MemberSpec`, `TypeSpec`, `OptionsSpec`, `ContextSpec`, `InterceptorSpec`, `ObjectMetadata`, `TypeRef` and `XsdFileInput` are `readonly record struct`s, and `XsdAlternative` and `XsdMemberDetails` are `sealed record`s, so the compiler writes their equality over every property. Arrays are `EquatableArray<T>`, which compares item by item and whose default value is the empty array. A second run over an edit that changes nothing a context is made from finds the context's output cached (`XmlSerializerGeneratorTests.UnrelatedEdit_LeavesTheGeneratedContextCached`).
- **Specs and diagnostics are separate outputs.** `TransformContext` returns a spec and the diagnostics found while it was built. A `Diagnostic` is never equal to the one of the run before, because its `Location` is in the syntax tree of one run, and that location is what lets `#pragma warning disable` suppress it (`PragmaWarningDisable_SuppressesTheDiagnosticOfAMember_AndOnlyThere`). So `SerializerGenerator` splits the result with two `Select`s: the specs (`TrackingNames.ContextSpecs`) feed the output that writes the contexts and, with the call sites, the one that writes the interceptors (`TrackingNames.InterceptorInputs`); the diagnostics (`TrackingNames.ContextDiagnostics`) feed an output that only reports them. After an edit in the file of a context that has a diagnostic, the context and interceptor outputs are cached and the diagnostics output is modified, and reports the same diagnostic at the same place in the edited tree; with no diagnostic, all three are cached (`UnrelatedEdit_LeavesAGeneratedContextWithADiagnosticCached`). The spec model holds no `Location`, symbol, syntax node or compilation. The XSD generator needs no split: its pipeline value, `XsdFileInput`, is strings, and its diagnostics are made inside the output step, which runs only when a schema file or its options change.

## Internal types

The generator emits into the **consuming compilation**. Internal POCOs **in that compilation** are fair game. `InternalsVisibleTo` friend assemblies are **not** automatically in the compilation — only types the generator actually sees as symbols in this compilation. No public-only restriction. This is an explicit improvement over BCL `XmlSerializer`.

---

[Index](README.md) · [Previous: Object mapping](09-object-mapping.md) · [Next: XSD source generation](11-xsd-source-generation.md)
