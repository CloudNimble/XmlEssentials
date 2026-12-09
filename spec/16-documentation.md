# Documentation

Part of the [XmlEssentials spec](README.md).

DotNetDocs.Sdk / Mintlify.

- Project: **`CloudNimble.XmlEssentials.Docs.docsproj`**.
- `IsDocumentationProject=true`
- API reference is generated from the XML documentation comments by `dotnet build`.
- Conceptual sections per namespace and type are the `.mdz` files under `conceptual/` (`summary`, `usage`, `examples`, `best-practices`, `patterns`, `considerations`, `related-apis`). The build merges them into the API reference pages.
- Root pages are `.mdx` files in the project folder. Navigation is declared in the `.docsproj` (`MintlifyTemplate/Navigation`). `docs.json` is generated; never edit it.

## Goal

The documentation should read like a Microsoft product, because the aim is for Microsoft to adopt the library. It is where developers and AI agents learn what the library does and what to expect from it. Reference text follows Microsoft's API reference guidelines; conceptual pages follow the .NET docs voice and the shape of the System.Text.Json documentation set.

## The documentation phase

Work the steps in order.

1. **XML documentation comments.** Correct every public type and member to the API reference rules below. Wording only: no signature, behavior, or visibility changes.
2. **Conceptual documentation.** Go through every `.mdz` file and extend it with complete samples, best practices, and the considerations a reader needs, as the Microsoft docs do.
3. **New guides.** How-to guides and migration guides under `guides/`.
4. **Root index.** A developer welcome: "the XML API you've been begging for", the direct comparison with System.Text.Json (speed, source generation, AOT, XML 1.1 support), and where to start.
5. **Quickstart.** Installing the package in an application and the basics, with best practices.
6. **Why XmlEssentials.** The backstory of [dotnet/runtime#125299](https://github.com/dotnet/runtime/issues/125299) and of how long .NET developers have asked for this.
7. **Benchmarks page.** A new root page that summarizes the benchmarks in plain numbers with short explanations.
8. **Mintlify features.** Code blocks for every example in `.mdx` and `.mdz` files, `Steps` for procedures, cards, icons, and color where they help. Do not hide content behind extra clicks.

## Decisions (2026-11-23)

- **Samples live in a project.** `CloudNimble.XmlEssentials.Samples` holds one numbered class file per sample (`01_Basics.cs`, and so on). Each docs page that shows a sample links to its file. `CloudNimble.XmlEssentials.Tests.Samples` calls every sample and asserts the output the page shows.
- **Full pass.** The root pages are rewritten from scratch. An `.mdz` file that already has useful detail keeps it.
- **Not every `.mdz` file is filled in.** Write a section only where it earns its place; not every class needs best practices.
- **Pages beyond the eight steps:** supported types, security, thread safety, source-generation modes, custom converters, polymorphism, XML conformance, and a map from the `System.Text.Xml` proposal's names to this library's.
- **Migration guides:** from `System.Xml.Serialization.XmlSerializer`, from `XmlReader` / `XmlWriter`, from `XDocument` / `XmlDocument`, and coming from System.Text.Json.
- **Why XmlEssentials** draws on the whole history of the request (other runtime issues, community threads), not only #125299.
- **Version:** the packages are 1.0.0 RTM. Install with `dotnet add package XmlEssentials`.
- **Navigation** for every new page is added in the `.docsproj`.
- **Out of scope:** the repository `README.md` and the package README (drafted elsewhere first), and an agents page (assess after Mintlify generates `llms.txt`).

## How the pieces are built

- **Samples.** One file per sample in `src/CloudNimble.XmlEssentials.Samples`, named `NN_Name.cs`, holding one static class whose first method is `Run` and whose further methods are further snippets. Model types are in `Models/<Area>/` and read like a real domain (`Models/Orders`, `Models/Telemetry`). Numbers: 01 to 05 getting started, 06 to 13 serialization, 14 to 19 shapes, 20 to 25 reader and writer, 26 to 30 DOM, 31 to 36 source generation and AOT, 37 to 39 reference, 40 to 46 migration and interop (46 converts between XML and JSON). The rules for what a sample shows are in [Samples](#samples) below.
- **Sample tests.** `src/CloudNimble.XmlEssentials.Tests.Samples` has one test class per area. Each test runs a sample method and compares what it printed (`SampleOutput.Capture`, `SampleOutput.CaptureAsync`) or the file it wrote (`SampleFolder`) with the complete text the page shows. The tests run under the invariant culture (`SampleTestSetup`), so the printed numbers are the same on every machine.
- **Pages.** A code block on a page is copied from a sample method, the output block is the string its test asserts, and the page links to the sample file on GitHub.
- **Conceptual files.** An `.mdz` file has no heading of its own, because the build adds `## Usage`, `## Examples`, and so on; subheadings inside it are `###`. `related-apis.mdz` is one fully qualified type name per line and nothing else. A section with nothing to say is left as the DotNetDocs placeholder (the file that starts with the `TODO` comment), which the build leaves out while `ShowPlaceholders` is `false`. Do not delete the file.
- **Analyzer rules.** `guides/analyzer-rules.mdx` is the one page that lists every `XMLESS` diagnostic. It opens with the bands, the `.editorconfig` line that sets a band's severity by category, and which rules come from the analyzers and which from the generator. Then it has one `##` heading per band and one `###` heading per sub-band ([29](29-diagnostic-ids.md#sub-bands)), each sub-band with its own table (Id, Severity, Message, Cause and fix) in id order. A new rule is appended as the last row of its sub-band's table; a rule in a sub-band with no rule yet adds that sub-band as a new last `###` of its band, and the first rule of a band adds the band as a `##` in band order. No existing row or heading moves. A band or sub-band with no rule has no heading. The Message column is the message as the compiler shows it, which is short and gives one fix ([29](29-diagnostic-ids.md#messages)); the "Cause and fix" column carries what the message leaves out: what the rule catches, what happens at run time if it is left, and the other fix when there is one. A message that varies is given as "Varies, for example:" and one real message. Other guides link to the page instead of repeating its table; a guide may keep a short table of the rules that concern it, such as the XSD guide's.
- **Build order.** The docs project reads the library's assembly and XML documentation from its `bin` folder; it has no reference to it. The solution file gives it a `BuildDependency` on `CloudNimble.XmlEssentials`, so a solution build runs it after the library and the API reference is never generated from a stale or missing assembly.
- **Checks.** `dotnet build` of the docs project regenerates the API reference and `docs.json`; `mint broken-links` and `mint validate` in the docs folder must pass.

## Samples

A sample is what a reader copies into an application. It reads a real document, does the one thing the page is about in as few lines as the API allows, and handles what a real application meets. The first method of a sample is the "that's it?" moment; further methods add one idea each. Fewer, better methods beat more methods.

### Artifacts

- Real inputs are files in `src/CloudNimble.XmlEssentials.Samples/artifacts/`, in subfolders by scenario (`orders/`, `telemetry/`, `soap/`, `feeds/`, `config/`, ...). They are written for this repository in recognisable real-world shapes (a purchase order, a SOAP response, a telemetry export); nothing is copied from a third party, and nothing is downloaded.
- Each artifact is realistic in size and content: a feed has dozens of items, an order has several lines. A sample prints what an application would (a total, the readings above a threshold, a count), not every item.
- Failure cases are artifacts too, named for what is wrong with them: `purchase-order-mismatched-tag.xml`, `purchase-order-bad-quantity.xml`, `purchase-order-with-dtd.xml`, `purchase-order-latin1.xml` (declares ISO-8859-1), `boiler-readings-truncated.xml` (ends in the middle of an element), `invoice-1042.xml` (a real document of another type, used where an order is expected), `nil-order.xml` (a document element marked `xsi:nil="true"`).
- An artifact whose size is the point says so in the sample that needs it: `feeds/engineering-blog.rss` holds a CDATA post longer than the 4 KB block the stream sample reads, so the buffer-growth code runs on a real feed, and `feeds/release-notes.rss` is the case where every token fits. `build/Contoso.Inventory.Generated.csproj` is a project file written without indentation, as a generator writes it: a sample that copies or removes the white space around a node is run on it as well as on the indented `build/Contoso.Inventory.Api.csproj`, so it never treats a neighbouring element as white space. A test runs the same sample on the failure artifact. Never trigger a failure with a constant string, an empty read loop, or a token the sample cancels itself.
- Artifacts are stored byte for byte: `.gitattributes` marks the folder `-text`. Write them with LF line ends, UTF-8 without a byte order mark, and a final line feed unless the file is about its bytes (a truncated file ends where it is cut). Positions in asserted messages depend on these bytes. `support/ticket-4471.xml` is about its bytes: it was exported on Windows, so every line, including the lines inside an attribute and an element, ends with CR LF, and the conformance sample shows what the reader makes of them. A check for CR in the artifacts expects it there and nowhere else.
- An artifact that another library writes is written by that library, not by hand. `archive/` holds documents that `System.Xml.Serialization.XmlSerializer` wrote for the classes as they were before the move (an order, two payments with `xsi:type`, and a shipment written to a `StringWriter`, whose declaration says `utf-16`). They were produced once with the real serializer in a file-based app outside the repository, so the migration sample reads what the old serializer really writes. An artifact whose size is the point is generated the same way (`orders/purchase-order-large.xml`, 150 lines and 24 KB) and says why in its comment.
- The Samples `.csproj` copies the folder to the output (`<None Update="artifacts\**\*">` with `CopyToOutputDirectory`), so it lands next to `CloudNimble.XmlEssentials.Tests.Samples.dll` for every target framework. The SDK leaves project files out of its default items, so the project also has `<None Include="artifacts\**\*.csproj" />` ahead of that `Update` for `build/Contoso.Inventory.Api.csproj`. Check a new kind of file with `dotnet msbuild -getItem:None` before relying on it being copied.
- `SampleArtifacts.GetPath("orders/purchase-order.xml")` returns the full path from `AppContext.BaseDirectory`. Tests use it; sample bodies never do, because a sample receives its path.
- Before you add an artifact, check whether an existing one already fits. Reuse keeps the pages consistent: samples 01 to 05 all read `orders/purchase-order.xml`.

### Signatures

| The sample | Signature | The body shows |
| --- | --- | --- |
| Reads a document | `Run(string path, TextWriter output)` | `File.OpenRead(path)`, `File.ReadAllBytes(path)` or `File.ReadAllText(path)`, whichever the API takes |
| Reads a body the host hands it | `ReadRequestBody(PipeReader body, TextWriter output)`, `(Stream body, ...)` | The call on the body as given. A `PipeReader` test uses `PipeReader.Create(file, new StreamPipeReaderOptions(bufferSize: 1024, minimumReadSize: 512))` so that the body arrives in several blocks |
| Writes a body the host hands it | `WriteResponseBody(IBufferWriter<byte> body)`, `Run(Stream body, ...)` | The writer created over the body; the test passes an `ArrayBufferWriter<byte>` or a `MemoryStream` and compares the bytes it holds |
| Reads one input and writes another | `Run(string sourcePath, string destinationPath)`, `Run(string readingsPath, Stream body)` | Both, in the order the reader would write them |
| Writes a file | `Run(string path)`, with no `TextWriter` when it prints nothing | `File.Create(path)`; the test reads the file |
| Edits a file | `Run(string path)`, or `(string path, TextWriter output)` when it also prints what it read | Read, change, write back to `path`; the test hands it a copy |
| Is asynchronous | `Task Name(..., TextWriter output)` | `await using`. A sample whose page shows cancellation, typically the long read, adds `CancellationToken cancellationToken = default` last and passes it to every call that takes one; the others leave it out |
| Handles a request | `Task Run(Stream request, Stream response)` | The asynchronous calls a web server's bodies need; the test passes a `FileStream` over an artifact and a `MemoryStream` |
| Works on several files at once | `TotalInParallel(string[] paths, TextWriter output)` | The work for each file, and the output in the order of `paths` |
| Has no input (an object built in code and printed) | `Run(TextWriter output)` | The object and the call |
| Needs a choice the caller makes | the choice is a parameter, such as `Type documentType`, `XmlSerializerOptions options`, `string rootName`, or `decimal price` | The test passes each choice the page shows |

- Input parameters come first and `TextWriter output` comes after them, then a `CancellationToken`. `output` stands in for `Console.Out`; the quickstart says so once.
- A sample never prints a path, a machine name, a time of day, or anything else that differs between machines. It may print `Path.GetFileName(path)`.
- Never write `NewLine = "\n"` unless the output has line breaks: indented output, or a tree or document whose text nodes hold the line breaks of the file it came from (`ChangeWithXmlNode` writes a project file back that way, without `Indented`). Then set it so the output is the same on every OS. A sample that writes a file in the style of a tool sets the tool's line ending instead, such as `"\r\n"` for a file Visual Studio writes.

### What a sample body may contain

- **No `!`.** A `Deserialize` result is nullable because a document element marked `xsi:nil="true"` reads as `null`. Handle it the way the scenario would: `?? throw new InvalidDataException("The file holds a nil order.")` where nil is not expected, a branch where nil means something (a sensor that was offline, a SOAP result for an order that does not exist). The throw or the branch is real code, so a test reaches it with an artifact (`nil-order.xml`, `checkpoint-none.xml`, `order-status-not-found.xml`). Two cases need no check: a value type, for which `Deserialize<T>` returns the value itself, and a record that the sample only prints (`output.WriteLine(setpoint)`), for which a nil document prints an empty line.
- **No code that never runs.** Every branch shown runs for some artifact a test hands the sample. If no realistic input reaches a branch, cut the branch.
- **No reference dumps.** A list of option defaults or enum members is a table on the page, not a sample.
- **No read-back that the page isn't about.** Deserializing what a serialize sample just wrote proves nothing to the reader; show the XML instead.
- **No ceremony.** No wrappers, helpers, or abstractions the reader would not write. The one helper a sample may have is one the language requires: a `ref struct` reader can't cross an `await`, so an `async` sample keeps it in a synchronous private method (`ReadFromSequencesAndStreams.CountReadings`), and the page shows that method whole.
- **No measurements.** A sample doesn't print what `GC.GetAllocatedBytesForCurrentThread` or a stopwatch reports. It uses the feature (a scratch buffer, a reused writer); the claim is prose on the page that cites a benchmark row or an `*AllocationTests` test.
- **What an application keeps, the sample keeps.** Options or a context that a real application creates once is a `static readonly` field of the sample class (`UseSourceGeneration.s_billing`, `SecurityAndThreadSafety.s_orders`), and the page shows the field beside the method. Options that one call needs, such as the limits of an upload check, stay local.
- **A nil result that means something is passed on.** Where the format at the other end has its own way to say "no value", the sample hands the `null` on instead of throwing: a nil XML delivery becomes JSON `null`, and JSON `null` becomes a nil document (`ConvertBetweenXmlAndJson`).
- **A context changes the calls in other samples.** An interceptor redirects every call that passes only a value for a type that a context lists or reaches, in the whole Samples project. A type that samples 01 to 30 read that way (`Models.Orders.PurchaseOrder`) is never listed on a context; the source-generation samples have their own models in `Models/Fulfillment`. A type that a sample reads is never listed on a context in the `Serialization` mode, because the generator redirects to the first context it finds, whatever its mode.
- **The proposal's examples keep the proposal's inputs.** `SystemTextXmlProposal` (45) runs the usage examples of the `System.Text.Xml` proposal, so its inputs are the strings the proposal shows, written in the code. It is the one sample that reads documents written in the code instead of artifacts. It prints records (`Contact`, `OrderLine`) instead of reading members through `!`.

### Tests

- One test per sample method and input. A sample with failure behaviour has a test per failure artifact, often a `[DataRow]` per file.
- The complete output is compared with `.Should().Be(...)`. A file a sample writes is read back and compared whole. An exception that escapes a sample is asserted with its exact type and, for well-formedness, encoding, and DTD errors, its exact message.
- A sample that writes or edits gets a `SampleFolder`: a temporary folder deleted at the end of the test, with `Copy(artifact)` for files the sample changes. Never let a sample write into `artifacts`.
- Async samples are run with `await SampleOutput.CaptureAsync(...)`. Cancellation is tested with a token that is already canceled.
- Testing for coverage is not allowed ([14](14-testing.md), rule 5). Never hand a sample a throwing `TextWriter`, and never add an input only to reach a branch.

### Pages

- The code block on a page is the body of the sample method, copied exactly. Name the artifact in the prose (`artifacts/orders/purchase-order.xml`) so the reader can open it.
- The output block is the string the test asserts. For a sample that writes a file, show the file and say so ("The file contains:"). When the file is long and the sample changes one part of it, show the part that changed and say so ("The file now starts like this:").
- When the same sample runs on several artifacts, show each file's output, in a table (File, Output) when each output is one line.
- Lead with the easy win. Keep prose plain; let the length of the code make the point.
- A reference dump (every token type, every option, every message a writer throws) is a table on the page, not a sample. When a section is about a feature no sample shows on its own, the prose points at the sample that uses it ("The catalog lookup skips every product it doesn't want") or gives the one-line call inline, rather than adding a method to show it.
- A conceptual `.mdz` page follows the same rules: its code block is copied from a sample method and its output is what the test asserts, or it has a table and a link to the guide section instead.
- A model block shows one type, as its file declares it: members in the file's order, no `using` directives, no namespace. Two types are two blocks.
- On a comparison page (the migration guides, System.Text.Json, the proposal map), the other library's side is a code block on the page, not a sample: the Samples project references no `System.Xml`. Both sides do the same job on the same artifact, and the other side is run on that artifact in a file-based app outside the repository before the page states its output. Where the two outputs differ (`XDocument.Save` adds a declaration and a byte order mark), the page says how.

## Rules for every page

- **Every claim is backed.** A performance statement cites a row of [benchmarks](15-benchmarks.md) or [optimization](23-optimization.md). XmlEssentials is faster than `System.Xml` on every measured row; it is not faster than System.Text.Json on most rows, and no page says it is.
- **Every sample is real.** A sample uses the public API as it exists and shows the output it produces.
- **No stale statements.** A page never describes a feature as missing after it ships (the first quickstart said `XmlSerializer` was not in the release).

## XML documentation comments: the rule sheet

Source: the [dotnet-api-docs wiki](https://github.com/dotnet/dotnet-api-docs/wiki) and [Recommended XML tags](https://learn.microsoft.com/dotnet/csharp/language-reference/xmldoc/recommended-tags), read 2026-11-23. The wiki shows `true`, `false`, and `null` in bold; in a doc comment that is `<see langword="true"/>`, `<see langword="false"/>`, `<see langword="null"/>`.

General: complete sentences that end with a period. Present tense, third person. Do not name the type in a parameter or return description, and do not just repeat the member's name.

### Summaries

| Member | Template |
| --- | --- |
| Class, struct | Begins with a present-tense verb: "Represents ...", "Provides ...". |
| Static or sealed class | The same, then "This class cannot be inherited." |
| Abstract base class | "Defines the core behavior of ... and provides a base for ...". |
| Interface | "Defines ...", "Provides ...", or "Exposes ...". |
| Exception class | "The exception that is thrown when ...". |
| Enum | "Specifies ..." or "Describes ...". |
| Enum member | A noun phrase: "A single-line border." |
| Field, constant | "Specifies ..." or "Represents ...". |
| Constructor (class) | "Initializes a new instance of the `<Class>` class." An overload adds how: "... using the specified options." |
| Constructor (struct) | "Initializes a new instance of the `<Struct>` struct." |
| Constructor (abstract class) | "Called from constructors in derived classes to initialize the `<Class>` class." |
| Property, read/write | "Gets or sets ...". Boolean: "Gets or sets a value that indicates whether ...". |
| Property, read/init | "Gets or initializes ...". Boolean: "Gets or initializes a value that indicates whether ...". |
| Property, read-only | "Gets ...". Boolean: "Gets a value that indicates whether ...". Do not add "This property is read-only." |
| Method | Begins with a present-tense verb: "Reads the next token ...". |
| Task-returning method | "Asynchronously `<verb>` ...". |
| `Dispose()` | "Releases the resources used by the current instance of the `<Class>` class." |
| Abstract member | "When overridden in a derived class, `<verb>` ...". |
| Method that always throws | "Throws a `<Exception>` exception in all cases." Remarks say why. |
| Operator | Begins with a verb. Conversion: "Converts a `<Type>` to a `<Type>`." |
| Overloads | Each overload's summary says what sets it apart by its parameters. |
| Explicit interface member | Copy the interface member's text. |

### Parameters

| Kind | Template |
| --- | --- |
| Boolean | "`true` to ...; otherwise, `false`." Both stated only when needed: "`true` to ...; `false` to ...". |
| `out` | "When this method returns, contains ... . This parameter is treated as uninitialized." |
| `ref` | "The ..., passed by reference." |
| Class, struct, interface | A noun phrase with an article: "The buffer to write to." |
| Enum | "One of the enumeration values that ...". Flags: "A bitwise combination of the enumeration values that ...". |
| Primitive or string | A noun phrase with an article: "The size of the buffer, in bytes." State units, limits, the default, and whether `null` is allowed. |
| Index | "The zero-based index of ...". |
| Array | "An array that contains ...". |

### Return values and property values

| Kind | Template |
| --- | --- |
| Boolean return | "`true` if ...; otherwise, `false`." |
| Boolean property (`<value>`) | "`true` if ...; otherwise, `false`. The default is `false`." |
| `Task<T>` / `ValueTask<T>` | "A task object that, when awaited, produces ...". |
| Object | A noun phrase with an article: "The new element." |
| Enum | "One of the enumeration values that ...". A property adds "The default is `<Member>`." |
| Primitive or string | A noun phrase: "The number of bytes written." A property adds the default when one matters. |
| Method that always throws | "This method doesn't return a value." |

The wiki has no template for the `Try` pattern. Use the Boolean return and `out` templates together.

### Exceptions

- The text is the condition, written as if "if" came before it, in the present tense: "`utf8Xml` is not well formed."
- Several conditions: one sentence each, joined by "-or-" on its own line.
- Thrown from a task: add "This exception is stored into the returned task."
- Always thrown: "In all cases."

### Remarks and tags

- Remarks hold what the summary, parameters, and return value cannot: usage detail, defaults tables, why a member always throws. Do not bury what a caller must know there; state it in the parameter or summary and point to the remarks.
- `<summary>` on every public type and member. `<value>` on properties. `<returns>` on methods. `<param>` and `<typeparam>` for every parameter. `<exception cref>` for each exception thrown directly.
- `<paramref>`, `<typeparamref>`, `<see cref>`, `<see langword>` in text. `<see href>` for an external link. `<c>` for inline code, `<example>` with `<code>` for samples.
- `<inheritdoc/>` on overrides and interface implementations.
- Repository rules still apply ([AGENTS.md](../AGENTS.md)): only `<param>` tags share a line with their content, and `<remarks>` is the last tag before the member.

## Conceptual pages: voice and style

Source: [.NET docs voice and tone](https://learn.microsoft.com/contribute/dotnet/dotnet-voice-tone), the [.NET docs style guide](https://learn.microsoft.com/contribute/dotnet/dotnet-style-guide), and the Microsoft Writing Style Guide ([top tips](https://learn.microsoft.com/style-guide/top-10-tips-style-voice), [step-by-step instructions](https://learn.microsoft.com/style-guide/procedures-instructions/writing-step-by-step-instructions), [headings](https://learn.microsoft.com/style-guide/scannable-content/headings)), read 2026-11-23.

- Conversational, second person ("you"), active voice, present tense. Avoid the future tense.
- Lead with what matters. Short sentences. Contractions are fine.
- Say what a thing is before saying why it matters. Define uncommon terms.
- Headings use sentence-style capitalization and have no closing punctuation. Keep them short and parallel within a level. No two headings in a row without text between them.
- Use the serial comma.
- Procedures are numbered steps: one action per step, each a complete sentence that starts with an imperative verb, and say where before what.
- Code font for keywords, type and member names, package names, and commands. Italic for file names and new terms.
- Page title of 60 characters or fewer; description of 115 to 145 characters.
- Samples come from working code.

## Structure to mirror

The System.Text.Json documentation set on Microsoft Learn, read 2026-11-23:

- **Overview**: how to get the library, namespaces and APIs, reflection vs. source generation, security information, thread safety.
- **How to**: serialize; deserialize; customize names and values; ignore properties; required properties; unmapped members; immutable types; configure options; references; polymorphism; use the DOM; use the writer; use the reader.
- **Migrate**: a table of differences, differences in default behavior, scenarios, then the DOM, reader, and writer compared with their older counterparts.
- **Supported types.**
- **Advanced**: reflection vs. source generation, source-generation modes, use source generation, custom converters, customize contracts.

---

[Index](README.md) · [Previous: Benchmarks](15-benchmarks.md) · [Next: Alternatives](17-alternatives.md)
