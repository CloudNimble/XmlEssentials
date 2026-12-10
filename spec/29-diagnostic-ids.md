# Diagnostic ids

Part of the [XmlEssentials spec](README.md).

This file is the rule for numbering `XMLESS` diagnostics: the ones the source generators and the analyzers report. The owner decided on 2026-11-30 that an id is four digits, that the thousands digit is a band that says what kind of mistake the diagnostic reports, and that every three-digit id assigned before then is retired and its diagnostic renumbered into a band. The same day the owner divided every band into sub-bands, so related rules stay together as the library grows, and moved the ids first given in a band into their sub-bands. Later that day the owner decided that a diagnostic is filed by its cause, not by what it does to the output ([rule 2](#rules)), and that a message is short and gives one concrete fix ([Messages](#messages)).

## Why bands

A band lets a reader tell the kind of mistake from the number, and lets a project set severity for a whole kind with one `.editorconfig` line. Microsoft's own families show what keeps a band scheme alive and what ends it (research of 2026-11-30, from the id lists in dotnet/roslyn, dotnet/msbuild and NuGet.Client):

| Family | Scheme | Outcome |
|---|---|---|
| C# (`CS`) | A range per compiler developer, then a block per language version | Only `CS2xxx` (command line) and `CS3xxx` (CLS compliance) mean anything. Since C# 9 an id is the next free number. |
| MSBuild (`MSB`) | A thousand per assembly, a block per task, written in a table that is checked on every allocation | Still honored. A full block opens an overflow block. |
| NuGet (`NU`) | A thousand per area, a hundred per reason, written in the source | Still honored for restore. |

The lesson taken: a band survives only when its table is written down and a new id is allocated from the table. This file is that table. The sub-bands are the hundred per reason that NuGet keeps, and the continuation rule is MSBuild's overflow block.

## The bands

An id is `XMLESS` and four digits. The thousands digit is the band. Every band is divided into [sub-bands](#sub-bands).

| Band | Ids | Category | What the diagnostic is about | What the developer changes to fix it |
|---|---|---|---|---|
| Not used | `XMLESS0000`–`XMLESS0099` | | Left blank, so no four-digit id reads like a retired three-digit one. | |
| Context and compilation setup | `XMLESS0100`–`XMLESS0999` | `XmlEssentials.Context` | The context declaration and what it lists: the shape of an `XmlSerializerContext`, `[XmlSerializable]`, `[XmlSourceGenerationOptions]`, two listed types with one name. Also what the compilation must be for the generator to run: the language version, the target framework, the package. | The context class or its attributes, or the project file |
| Type shape | `XMLESS1000`–`XMLESS1999` | `XmlEssentials.TypeShape` | A type that cannot be serialized, constructors, how an instance is created or populated, the shape of a collection or dictionary type. | The type declaration or its constructors |
| Member mapping | `XMLESS2000`–`XMLESS2999` | `XmlEssentials.MemberMapping` | How a member is mapped: element, attribute or text; required, ignored and included members; `IsNullable`; extension data; mixed content; CDATA; collections and choices; value handling; attributes on one member that disagree; a member whose declared type its mapping cannot take. | The attributes on a member, or its declared type |
| Names and namespaces | `XMLESS3000`–`XMLESS3999` | `XmlEssentials.Naming` | XML names, naming policies, `[XmlRoot]`, names of enum members, two members with one XML name, namespace declarations and prefixes. | A name, a namespace or a prefix |
| Polymorphism | `XMLESS4000`–`XMLESS4999` | `XmlEssentials.Polymorphism` | Derived types, discriminators, closed types, unions, `System.Xml.Serialization.XmlIncludeAttribute`. | The derived-type declarations |
| Converters and contracts | `XMLESS5000`–`XMLESS5999` | `XmlEssentials.Converters` | `[XmlConverter]`, converter types, modifiers, callbacks. | A converter or a contract change |
| Usage | `XMLESS6000`–`XMLESS6999` | `XmlEssentials.Usage` | A call to the library that is wrong, wasteful or unsafe: the serializer, the reader, the writer, the DOM. | A call site |
| API lifecycle | `XMLESS7000`–`XMLESS7999` | `XmlEssentials.Lifecycle` | A member that is obsolete or experimental. The compiler reports these from `[Obsolete(DiagnosticId = …)]` and `[Experimental]`. | A use of the member |
| XSD input | `XMLESS8000`–`XMLESS8999` | `XmlEssentials.XsdInput` | A schema that is wrong: a file that cannot be read or resolved, or a schema that breaks XML Schema or XML naming. | The schema or the project's `AdditionalFiles` |
| XSD output | `XMLESS9000`–`XMLESS9999` | `XmlEssentials.XsdOutput` | A valid schema whose generated types have colliding names, cannot read or write a document as the schema describes it, or do not act on something the schema says. | A name in the schema, or the generation settings; often nothing, because the schema is right |

Severity is not part of the band. An error and a warning about the same kind of mistake are neighbors. A diagnostic that says an attribute or an option has no effect is in the band of that attribute or option, not in a band of its own.

Every descriptor in a band has that band's category. `.editorconfig` sets severity by id, by category or for everything, and has no form that takes a range of ids, so the category is what lets one line configure a band:

```ini
dotnet_analyzer_diagnostic.category-XmlEssentials.Usage.severity = suggestion
```

### Sub-bands

A sub-band groups the rules about one thing inside a band. It starts at a multiple of 100 and ends where the Ids column of this table says: one hundred, or more where the table gives it more (the reader, the writer, security and limits, and the two halves of API lifecycle). A new id is the next unused number in its sub-band. A hundred that no row of a band covers is unassigned, and is where a new sub-band of that band goes. A sub-band has no category of its own: its descriptors have the band's.

| Band | Sub-band | Ids | Holds |
|---|---|---|---|
| Context and compilation setup | Context declaration | `XMLESS0100`–`XMLESS0199` | The context class: partial, base class, containing types |
| | Listed types | `XMLESS0200`–`XMLESS0299` | `[XmlSerializable]`: duplicate type names, `TypeInfoPropertyName`, a listed type the context cannot hold |
| | Generation options | `XMLESS0300`–`XMLESS0399` | `[XmlSourceGenerationOptions]` values and the generation mode |
| | Compilation setup | `XMLESS0900`–`XMLESS0999` | Language version, target framework, package |
| Type shape | Unsupported types | `XMLESS1000`–`XMLESS1099` | A type that cannot be serialized |
| | Constructors | `XMLESS1100`–`XMLESS1199` | `[XmlConstructor]`, which constructor binds |
| | Creation and population | `XMLESS1200`–`XMLESS1299` | Object creation handling, populating, callbacks on the type |
| | Collections and dictionaries | `XMLESS1300`–`XMLESS1399` | The shape of a collection or dictionary type |
| Member mapping | Placement | `XMLESS2000`–`XMLESS2099` | Element, attribute or text; attributes that put one member in two places |
| | Required, ignored and included members | `XMLESS2100`–`XMLESS2199` | `[XmlRequired]`, `required`, `[XmlIgnore]`, `[XmlInclude]` |
| | Null and nil | `XMLESS2200`–`XMLESS2299` | `IsNullable`, `xsi:nil` |
| | Mixed content and CDATA | `XMLESS2300`–`XMLESS2399` | `[XmlMixed]`, `[XmlCData]` |
| | Extension data and unmapped members | `XMLESS2400`–`XMLESS2499` | `[XmlExtensionData]`, unmapped member handling |
| | Collections and choices | `XMLESS2500`–`XMLESS2599` | `[XmlArray]`, `[XmlArrayItem]`, the alternatives of `[XmlElement<T>]` |
| | Value handling | `XMLESS2600`–`XMLESS2699` | Number handling, formats |
| Names and namespaces | XML names | `XMLESS3000`–`XMLESS3099` | Valid names, naming policies, two members with one name, attribute names that declare a namespace |
| | The document element | `XMLESS3100`–`XMLESS3199` | `[XmlRoot]` |
| | Namespaces and prefixes | `XMLESS3200`–`XMLESS3299` | `[XmlNamespaceDeclaration]`, namespace URIs, prefixes |
| | Enum member names | `XMLESS3300`–`XMLESS3399` | Names of enum values |
| Polymorphism | Derived type declarations | `XMLESS4000`–`XMLESS4099` | `[XmlDerivedType]`, `System.Xml.Serialization.XmlIncludeAttribute` |
| | Discriminators | `XMLESS4100`–`XMLESS4199` | Names, values and placement |
| | Closed types | `XMLESS4200`–`XMLESS4299` | Inference and closed hierarchies |
| | Unions | `XMLESS4300`–`XMLESS4399` | |
| Converters and contracts | Converters | `XMLESS5000`–`XMLESS5099` | `[XmlConverter]`, converter types and factories |
| | Modifiers | `XMLESS5100`–`XMLESS5199` | Contract changes |
| | Callbacks | `XMLESS5200`–`XMLESS5299` | |
| Usage | Serializer calls | `XMLESS6000`–`XMLESS6099` | |
| | Options and contexts | `XMLESS6100`–`XMLESS6199` | |
| | The reader | `XMLESS6200`–`XMLESS6399` | |
| | The writer | `XMLESS6400`–`XMLESS6599` | |
| | The DOM | `XMLESS6600`–`XMLESS6699` | |
| | Encodings, HTTP and everything else | `XMLESS6700`–`XMLESS6799` | |
| | Security and limits | `XMLESS6800`–`XMLESS6999` | A diagnostic about input that is not trusted is here, whichever API the call is to |
| API lifecycle | Obsolete members | `XMLESS7000`–`XMLESS7499` | |
| | Experimental members | `XMLESS7500`–`XMLESS7999` | |
| XSD input | Schema files | `XMLESS8000`–`XMLESS8099` | A file that cannot be loaded or resolved; DTDs; includes and imports |
| | Invalid schemas | `XMLESS8100`–`XMLESS8199` | The schema breaks XML Schema or XML naming |
| XSD output | Generated names | `XMLESS9000`–`XMLESS9099` | Valid components whose generated names collide |
| | Fidelity | `XMLESS9100`–`XMLESS9199` | A valid schema the generated types cannot read or write as it describes |
| | Not acted on | `XMLESS9200`–`XMLESS9299` | A valid construct the generator does not act on; the documents stay the same |
| | Generation settings | `XMLESS9300`–`XMLESS9399` | |

Unassigned hundreds today: `XMLESS0400`–`XMLESS0899`, `XMLESS1400`–`XMLESS1999`, `XMLESS2700`–`XMLESS2999`, `XMLESS3400`–`XMLESS3999`, `XMLESS4400`–`XMLESS4999`, `XMLESS5300`–`XMLESS5999`, `XMLESS8200`–`XMLESS8999` and `XMLESS9400`–`XMLESS9999`. Usage and API lifecycle have none.

### What the bands were checked against

On 2026-11-30 the bands were checked against every diagnostic System.Text.Json has or is reported for (its generator's `SYSLIB1030`–`1039`, `1220`–`1229` and `1240`–`1244`, its obsoletions, and the code-analysis rules about its APIs, such as `CA1869` and `CA2026`), against each System.Text.Json capability this library does not have yet, and against the areas only XML has. Each one has a band. The first table had none for three kinds, which is why the context band took in compilation setup and the two unassigned thousands became usage and API lifecycle.

| Kind that had no band | Example in .NET | Band now |
|---|---|---|
| The compilation cannot run the generator | `SYSLIB1221`, the C# language version | Context and compilation setup |
| A call site | `CA1869`, cache and reuse the options | Usage |
| An obsolete or experimental member | `SYSLIB0020`, `SYSLIB0049` | API lifecycle |

Trimming and Native AOT warnings (`IL2026`, `IL3050`) are the linker's and the compiler's, from `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`. They have no `XMLESS` id. A diagnostic of this library's own that says a call takes the reflection path where a context has the type is usage.

## Rules

1. **A new id is the next unused number in its sub-band.** The first id of a sub-band is its lowest number. Look the number up in [the register](#the-register); do not take it from the descriptors file alone.
2. **The band and the sub-band are those of the cause.** An input that is wrong is an input diagnostic, whatever it would do to the output. A valid input whose result is wrong, ambiguous or lossy is an output diagnostic: two correct options that together make the output unreadable belong on the output side. One diagnostic reports one cause; a descriptor that reports two kinds of cause is split into two. The cause is what the developer changes to fix the diagnostic, the last column of the band table, and the band of a diagnostic is the band of the fix its message gives ([Messages](#messages)). A rule about two attributes on a member is member mapping even when one of them is `[XmlConverter]`. A rule about the namespace a type's document element has is names and namespaces even though it is reported on a type. Inside the band, the sub-band is the one whose "Holds" column names the cause.
3. **Related rules are neighbors because they share a sub-band.** A rule that arrives later takes the next number in its sub-band. No number is held back inside a sub-band for a rule that might come; the sub-bands are the only reservation.
4. **An id that was in a release is never given a second meaning.** A release is a version tag (`v1.0.0`, `v1.0.1`, …). A retired id stays in this file as retired, with what it meant. An old `NoWarn` entry, `.editorconfig` severity or `#pragma` must not attach to another rule.
5. **An id that was never in a release may be renumbered or reused** until the release that first carries it.
6. **A four-digit id is never renumbered after a release**, to move it to another band, another sub-band, or for any other reason.
7. **A full sub-band continues in a new sub-band of the same band**, in a hundred of that band that no row covers, and the sub-band table gains a row that names it as the continuation. A band with no unassigned hundred left (today usage and API lifecycle) is the owner's decision: a fifth digit, or room taken from a band that has it. The band table then gains a row that says what was done.
8. **A descriptor's category is its band's**, from the band table. A sub-band has no category.
9. **The documentation has one table per sub-band, in id order.** `guides/analyzer-rules.mdx` has a `##` heading per band and a `###` heading per sub-band that has a rule, each with its own table. A new rule is a new last row of its sub-band's table, and no existing row moves; the first rule of a sub-band adds it as a new last `###` of its band. [16](16-documentation.md) has the page's layout.
10. **The register changes in the commit that adds, retires or renames a diagnostic.** `spec/10-source-generation.md` and `spec/11-xsd-source-generation.md` say what each diagnostic means; this file says which numbers are taken.

## Messages

The owner's rule of 2026-11-30: a message is to the point, has no needless words, and offers one concrete fix.

- **What is wrong, on what, then the one thing to do.** Name the type, member, attribute or schema node. Two short sentences at most; aim for one.
- **One fix, and a concrete one:** the attribute, property, modifier or file to change, by name. Never "X or Y", never "consider", never a list. When two fixes are valid, give the one that keeps what the developer most likely meant; the docs page may name the other.
- **No consequence narration** ("and the serializer refuses the type when it is first used"), no restating the title, no "which cannot be used together", no filler ("in order to", "please", "note that"). What happens at run time goes in the "Cause and fix" column of the docs page ([16](16-documentation.md)).
- **The title is a noun phrase** of a few words that names the mistake. It does not repeat the message.
- **The band of a diagnostic is the band of the fix its message gives** ([rule 2](#rules)).
- **A message about a valid schema** (Fidelity, Not acted on) states what the generated types do in one sentence and stops: the schema is right, so there is nothing for the developer to change. This is a proposal for the owner to confirm, since it gives no fix.

Every message ends with a period. Roslyn's `RS1032` refuses a one-sentence message that ends with one, so a fixed message is always two sentences: what is wrong, then the fix. An exception the runtime library throws for the same mistake says the same thing and gives the same fix, in the runtime's own forms (`[XmlIgnoreAttribute]`, `Nullable<System.Int32>`, a placement named by where it puts the member).

| Id | Before | After |
|---|---|---|
| `XMLESS3100` | '*type*' sets both XmlRootAttribute.Namespace and XmlRootAttribute.InheritNamespace, and the serializer refuses the type when it is first used; set Namespace to name the namespace of the document element, or InheritNamespace to take the namespace of the base class, not both | '*type*' sets both XmlRootAttribute.Namespace and InheritNamespace. Remove InheritNamespace. |
| `XMLESS2003` | '*member*' has both [*A*] and [*B*], which cannot be used together, and the serializer refuses the type when it is first used; keep [*A*] or [*B*] | '*member*' has both [*A*] and [*B*]. Remove [*B*]. |
| `XMLESS8101` | The element '*name*' that '*owner*' refers to is not in the schema. It is mapped as a string. | The element '*name*' that '*owner*' refers to is not in the schema. Declare a global element named '*name*'. |

A descriptor whose message varies has the format `{0}`, and each of its messages is a field of `XsdMessages` in the generator, so every message is written in one place. `XmlDiagnosticDescriptors_EachMessage_EndsWithAPeriod_OffersNoChoice_AndIsLongerThanItsTitle` in `SourceGenerationInternalsTests` holds every fixed format and every `XsdMessages` template to what can be checked without judging style: no " or ", no "consider", a final period, and a title shorter than the message.

## The register

Every id, in order.

| Id | Sub-band | Reports | Severity | Was | State |
|---|---|---|---|---|---|
| `XMLESS0100` | Context declaration | The annotated type is not a partial class that inherits `XmlSerializerContext` | Error | `XMLESS001` | Assigned |
| `XMLESS1000` | Unsupported types | The type itself cannot be serialized: a pointer, `IntPtr`, `UIntPtr`, an open generic type | Error | `XMLESS002` | Assigned |
| `XMLESS1100` | Constructors | More than one bindable constructor | Error | `XMLESS005` | Assigned |
| `XMLESS1101` | Constructors | No `[XmlConstructor]`, no public constructor, and no parameterless constructor the generated code may call | Error | `XMLESS002`, in part | Assigned |
| `XMLESS1102` | Constructors | A parameter of the chosen constructor fills no member and has no default value | Error | `XMLESS002`, in part | Assigned |
| `XMLESS2000` | Placement | A complex type is mapped as an XML attribute | Error | `XMLESS003` | Assigned |
| `XMLESS2001` | Placement | A complex type is mapped as the text of an element | Error | `XMLESS015` | Assigned |
| `XMLESS2002` | Placement | More than one simple-content member | Error | `XMLESS004` | Assigned |
| `XMLESS2003` | Placement | Two attributes of a member put it in different places in the document | Error | `XMLESS023` | Assigned |
| `XMLESS2100` | Required, ignored and included members | A required member is marked as never read | Error | `XMLESS017` | Assigned |
| `XMLESS2200` | Null and nil | `IsNullable` is `true` on a member whose type cannot be null | Error | `XMLESS019` | Assigned |
| `XMLESS2201` | Null and nil | `IsNullable` on an element or array attribute is never read | Warning | `XMLESS020` | Assigned |
| `XMLESS2202` | Null and nil | `IsNullable` disagrees with the rest of the member's mapping | Warning | `XMLESS021` | Assigned |
| `XMLESS2203` | Null and nil | The element attributes of a member set `IsNullable` to both values | Error | `XMLESS022` | Assigned |
| `XMLESS3000` | XML names | A mapped name is not a valid XML name | Error | `XMLESS006` | Assigned |
| `XMLESS3001` | XML names | An attribute member is mapped to `xmlns` or to a name in the `xmlns` namespace | Error | — | Assigned |
| `XMLESS3100` | The document element | `[XmlRoot]` sets both `Namespace` and `InheritNamespace` | Error | `XMLESS008` | Assigned |
| `XMLESS3101` | The document element | `[XmlRoot]` sets `InheritNamespace` on a type with no base class | Error | `XMLESS009` | Assigned |
| `XMLESS4000` | Derived type declarations | `System.Xml.Serialization.XmlIncludeAttribute`, or `[XmlInclude]` on a type | Error | `XMLESS007` | Assigned |
| `XMLESS8000` | Schema files | A schema file cannot be read or is not a schema, has a DTD, or an include or import of it cannot be resolved | Error | `XMLESS010` | Assigned |
| `XMLESS8100` | Invalid schemas | A name the schema declares or refers to is not a valid XML name | Error | `XMLESS013` | Assigned |
| `XMLESS8101` | Invalid schemas | A construct XML Schema does not allow, which is left out | Warning | `XMLESS018` and `XMLESS011`, in part | Assigned |
| `XMLESS8102` | Invalid schemas | Two complex types of one name | Error | `XMLESS012`, in part | Assigned |
| `XMLESS9000` | Generated names | Two valid components produce one generated C# name | Error | `XMLESS012` | Assigned |
| `XMLESS9100` | Fidelity | A valid schema allows something the generated types cannot read or write | Warning | `XMLESS018` | Assigned |
| `XMLESS9200` | Not acted on | A valid construct the generator does not act on; documents stay the same | Info | `XMLESS011` | Assigned |

Renumbering into bands changed the id and, by rule 8, the category. Filing by cause moved report sites between descriptors, and the message rule rewrote every title and message; the severities stayed, except where a report site moved to a descriptor of another severity (below). No descriptor has a help link.

Filing by cause, on 2026-11-30, moved these report sites. None of the ids involved was in a release, so by rule 5 they could move and be reused.

| Was | Report sites | Now |
|---|---|---|
| `XMLESS1000` | No constructor to choose | `XMLESS1101` |
| `XMLESS1000` | A parameter of the chosen constructor fills no member and has no default | `XMLESS1102` |
| `XMLESS9001` | Every site: an invalid name in the schema | `XMLESS8100` |
| `XMLESS9100` | Constructs XML Schema rejects: an element outside the XML Schema namespace, a declaration with no name, a reference with no `ref` or with no local name, a derivation with no `base`, a simple restriction with both or neither of `base` and a nested type, occurrences that are not numbers or whose minimum is above the maximum, a type, element, attribute, group or attribute group that is not in the schema, a type with an undeclared prefix, a complex content base that is not a complex type, an element of a substitution group whose type does not derive from the head's | `XMLESS8101` |
| `XMLESS8100` (Info) | An identity constraint outside an element declaration, an element where its parent's content model does not allow it, a `substitutionGroup` on a local element | `XMLESS8101` (Warning) |
| `XMLESS8100` (Info) | `xs:redefine`, whose components are not generated | `XMLESS9100` (Warning) |
| `XMLESS8100` | `xs:notation`, `xs:assert`, a restriction of a complex type, a choice of non-elements, a `default` or `fixed` value that is not applied | `XMLESS9200` |
| `XMLESS9000` | A second complex type of one name in one schema | `XMLESS8102` |
| None | `xs:openContent`, which the generated class has no member for (it was "ignored" with no report of the loss) | `XMLESS9100` |

The first numbering of 2026-11-30 gave ids at the start of each band, before there were sub-bands: `XMLESS1001`, `XMLESS2004` to `XMLESS2008`, `XMLESS3001`, `XMLESS3002`, `XMLESS8001` and `XMLESS9002`. They moved to the ids above the same day. None was in a release, so by rule 5 none is retired; those that fall in a sub-band are free and are the next ids of their sub-band below.

The next id in each sub-band:

| Band | Sub-band | Next id |
|---|---|---|
| Context and compilation setup | Context declaration | `XMLESS0101` |
| | Listed types | `XMLESS0200` |
| | Generation options | `XMLESS0300` |
| | Compilation setup | `XMLESS0900` |
| Type shape | Unsupported types | `XMLESS1001` |
| | Constructors | `XMLESS1103` |
| | Creation and population | `XMLESS1200` |
| | Collections and dictionaries | `XMLESS1300` |
| Member mapping | Placement | `XMLESS2004` |
| | Required, ignored and included members | `XMLESS2101` |
| | Null and nil | `XMLESS2204` |
| | Mixed content and CDATA | `XMLESS2300` |
| | Extension data and unmapped members | `XMLESS2400` |
| | Collections and choices | `XMLESS2500` |
| | Value handling | `XMLESS2600` |
| Names and namespaces | XML names | `XMLESS3002` |
| | The document element | `XMLESS3102` |
| | Namespaces and prefixes | `XMLESS3200` |
| | Enum member names | `XMLESS3300` |
| Polymorphism | Derived type declarations | `XMLESS4001` |
| | Discriminators | `XMLESS4100` |
| | Closed types | `XMLESS4200` |
| | Unions | `XMLESS4300` |
| Converters and contracts | Converters | `XMLESS5000` |
| | Modifiers | `XMLESS5100` |
| | Callbacks | `XMLESS5200` |
| Usage | Serializer calls | `XMLESS6000` |
| | Options and contexts | `XMLESS6100` |
| | The reader | `XMLESS6200` |
| | The writer | `XMLESS6400` |
| | The DOM | `XMLESS6600` |
| | Encodings, HTTP and everything else | `XMLESS6700` |
| | Security and limits | `XMLESS6800` |
| API lifecycle | Obsolete members | `XMLESS7000` |
| | Experimental members | `XMLESS7500` |
| XSD input | Schema files | `XMLESS8001` |
| | Invalid schemas | `XMLESS8103` |
| XSD output | Generated names | `XMLESS9001` |
| | Fidelity | `XMLESS9101` |
| | Not acted on | `XMLESS9201` |
| | Generation settings | `XMLESS9300` |

## Retired three-digit ids

Every three-digit id is retired. None is assigned again.

| Id | In `v1.0.0` and `v1.0.1` | Became |
|---|---|---|
| `XMLESS001` | Yes | `XMLESS0100` |
| `XMLESS002` | Yes | `XMLESS1000`; its constructor sites `XMLESS1101` and `XMLESS1102` |
| `XMLESS003` | Yes | `XMLESS2000` |
| `XMLESS004` | Yes | `XMLESS2002` |
| `XMLESS005` | Yes | `XMLESS1100` |
| `XMLESS006` | Yes | `XMLESS3000` |
| `XMLESS007` | Yes | `XMLESS4000` |
| `XMLESS008` | No | `XMLESS3100` |
| `XMLESS009` | No | `XMLESS3101` |
| `XMLESS010` | Yes | `XMLESS8000` |
| `XMLESS011` | Yes | `XMLESS9200`; its sites for invalid schemas `XMLESS8101`, and `xs:redefine` `XMLESS9100` |
| `XMLESS012` | Yes | `XMLESS9000`; a second complex type of one name `XMLESS8102` |
| `XMLESS013` | Yes | `XMLESS8100` |
| `XMLESS014` | No | Nothing. Retired before `v1.0.0`. |
| `XMLESS015` | Yes | `XMLESS2001` |
| `XMLESS016` | No | Nothing. Retired before `v1.0.0`. |
| `XMLESS017` | Yes | `XMLESS2100` |
| `XMLESS018` | Yes | `XMLESS9100`; its sites for invalid schemas `XMLESS8101` |
| `XMLESS019` | No | `XMLESS2200` |
| `XMLESS020` | No | `XMLESS2201` |
| `XMLESS021` | No | `XMLESS2202` |
| `XMLESS022` | No | `XMLESS2203` |
| `XMLESS023` | No | `XMLESS2003` |

A project that names a three-digit id in `NoWarn`, in `.editorconfig` or in a `#pragma` names the four-digit id instead. The owner made this change once, on 2026-11-30, to start the bands; rule 6 holds from then on.

`XMLESS008` and `XMLESS009` had earlier meanings that were retired before `v1.0.0`, as `XMLESS014` and `XMLESS016` were. They were reused for the `[XmlRoot]` rules ([decision 98](24-doc-findings-resolution.md)) before this scheme, and those rules are now `XMLESS3100` and `XMLESS3101`.

## Open points

- **A release-tracking file.** The generator project has no `AnalyzerReleases.Shipped.md` and turns `RS2008` off. With one, the build would check rule 4. Not decided.

## Progress

- 2026-11-30: the scheme is written, four digits with a thousand per band, and every diagnostic has its new id in the register.
- 2026-11-30: the ids and the band categories are applied to the descriptors, the tests, the guides and the specs ([decision 99](24-doc-findings-resolution.md)).
- 2026-11-30: every band is divided into sub-bands; ten ids moved into theirs (`XMLESS1001` → `XMLESS1100`, `XMLESS2004` → `XMLESS2100`, `XMLESS2005`–`XMLESS2008` → `XMLESS2200`–`XMLESS2203`, `XMLESS3001` and `XMLESS3002` → `XMLESS3100` and `XMLESS3101`, `XMLESS8001` → `XMLESS8100`, `XMLESS9002` → `XMLESS9100`) in the descriptors, the tests, the guides and the specs. `XmlDiagnosticDescriptors_EachId_IsFourDigitsInAListedSubBand_AndHasItsBandsCategory` in `SourceGenerationInternalsTests` holds every descriptor to rules 1 and 8: its id lies in a sub-band listed here and its category is its band's. The diagnostics table of the source-generation guide became `guides/analyzer-rules.mdx`, one table per sub-band (rule 9).
- 2026-11-30: every diagnostic is filed by its cause (rule 2) and every message obeys [Messages](#messages). The XSD bands are input that is wrong (Schema files, Invalid schemas) and valid input with a bad result (Generated names, Fidelity, Not acted on; Generation settings moved to `XMLESS9300`). The moves are in the table under [the register](#the-register): `XMLESS9001` became `XMLESS8100`, the old `XMLESS8100` became `XMLESS9200`, and `XMLESS1101`, `XMLESS1102`, `XMLESS8101` and `XMLESS8102` are new. Every title and message was rewritten, the XSD messages became the templates of `XsdMessages`, and the runtime exceptions for the same mistakes say the same. `XmlDiagnosticDescriptors_EachMessage_EndsWithAPeriod_OffersNoChoice_AndIsLongerThanItsTitle` holds the messages to what can be checked mechanically.
- 2026-12-09: `XMLESS3001` is assigned, the next id of the XML names sub-band, for an attribute member mapped to a namespace declaration (`xmlns`, or any name in the `xmlns` namespace). Its message gives the fix of the binder's exception for the same member ([10](10-source-generation.md)).

---

[Index](README.md) · [Previous: Typed first](28-typed-first.md)
