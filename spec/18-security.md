# Security & privacy considerations

Part of the [XmlEssentials spec](README.md).

| Threat | Severity | Mitigation |
| --- | --- | --- |
| XXE / external entity | **Critical** | DTD is a hard error. No entity resolver, no network fetch, no file fetch. |
| Billion laughs (entity expansion) | **Critical** | No general entities. Five predefined only. |
| Deeply nested elements | High | `MaxDepth` default 64. `0` means default, not unlimited. |
| Attribute / name / text bombs | High | `MaxAttributeCount` (includes xmlns*), `MaxNameByteCount`, `MaxTextByteCount` (text, CDATA, attribute values, processing instruction data), `MaxCommentByteCount`. `0` on these means table default. |
| Unbounded stream deserialize | High | `MaxDocumentByteCount` `0` = unbounded **by choice**. When set, enforce **while** buffering, not after. Callers who leave 0 accept memory DoS. |
| Quadratic well-formedness | Medium | The reader's namespace work is linear in the input: a prefix lookup, an attribute duplicate check, and keeping a namespace name each cost about the same whatever the document declares ([Algorithmic complexity](#algorithmic-complexity)). Skip-validation writer path documented as unsafe for untrusted output. |
| SSRF via `xsi:schemaLocation` | Low | We do not fetch schemas. Attribute is data. |
| Sensitive data in XML | Medium | Library does not log payload values. Callers' problem. |
| HashDoS on extension data keys | Low | `XmlName` dictionary uses ordinal string hash (framework). |

No authentication, no PII store, no telemetry. Schema files are compile-time AdditionalFiles only; the generator must not fetch URLs. `<!DOCTYPE` in instance **or** schema documents is `XmlException` / XMLESS8000. `WriteRawValue(..., skipInputValidation: true)` is the unsafe hatch; document it as "do not use on untrusted input".

Privacy: none. The library does not phone home.

DoS limits: [XML fidelity](02-xml-fidelity.md#dos-limits-defaults). DTD rejection: [XML fidelity](02-xml-fidelity.md#rejected-constructs-errors-not-silent-skip).

## Algorithmic complexity

The limits above bound the size of what the reader holds. They do not bound how much work a byte of input can cost. A document can be shaped to make the reader repeat work for each byte: the .NET December 2026 servicing release fixed this kind of flaw in System.Text.Json (CVE-2026-128145: a duplicate-property set kept at its largest size made each later object pay to clear it; CVE-2026-136570: unbounded caching of unmapped property names). On 2026-12-08 the reader was examined for the same kind of flaw. Four were found and fixed, and a fifth was made linear.

### What was wrong

| Path | Before | Cost an attacker could cause |
| --- | --- | --- |
| Duplicate check, more than 16 attributes | Attributes went into a hash table by local name only, because two prefixes can be bound to one namespace name. Attributes `p0:x` to `p999:x` all fell in one place and were compared in pairs, each comparison reading both namespace names. The hash was an unseeded FNV-1a, so different local names could also be chosen to collide. | Quadratic in the attribute count (up to `MaxAttributeCount`, 1000) times the length of the namespace names (up to `MaxTextByteCount`, 16 MB). |
| Duplicate check, 16 attributes or fewer | Every pair with one local name compared the two namespace names byte for byte. | 120 comparisons of namespace names per start tag. Sixteen 1 MB names declared once made every 100-byte child cost about 3.7 ms. |
| Prefix lookup | A miss in the 8-slot prefix cache searched every binding in scope. | The attribute count times the bindings in scope, which `MaxDepth` × `MaxAttributeCount` allows up to 64,000. |
| Kept namespace names | A namespace name that is not a slice of the buffer (one with a character reference, or one carried in a reader state) was looked up by comparing it with every name kept before it, and a binding found its kept name with `Array.IndexOf`. | Quadratic in the declarations that need a copy. |
| Resuming from a state | A new reader pushes every binding in scope again, and each push did the two linear lookups above. | Quadratic per block: 16,000 bindings in 4 KB blocks took 17.4 s for a 340 KB document. `DeserializeAsyncEnumerable` resumes a reader for each block it reads. |

### What changed

- `NamespaceBinding.UriHash` holds the hash of the namespace name, taken once when the binding is declared. Two attributes with one local name are compared by namespace name only when those hashes match (`AttributeNamespacesEqual`), in both duplicate-check paths. The table path hashes the local name and the namespace hash together.
- `XmlNameHash` is `HashCode`, seeded at random in each process, so names cannot be chosen in advance to collide.
- Past `NamespaceIndexThreshold` (64) bindings in scope, the reader looks prefixes up in a hash index (`FindIndexedBinding`), and the default namespace through the same index. Below 64 it searches as before: real documents declare up to a few dozen prefixes (an OpenDocument file declares 36 on one tag), searching them is faster than hashing, and the 0 B reads in `*AllocationTests` stay 0 B.
- The kept names are an `XmlInternTable`, an object every copy of the reader shares, with a hash index past `InternIndexThreshold` (8) names.
- `XmlHashChain` keeps both indexes. Taking a binding off the stack leaves the index as it is, and a lookup passes over an entry at or past the count, so a copy of the reader that reads ahead (`TryReadWithReadAhead`, `TrySkipPartial`) and is thrown away leaves the original's index correct. Reusing an entry first drops it, and every newer entry, from the buckets it was in and goes to, and every link points to an older entry, so a chain always ends.

### Before and after

`Utf8XmlReaderWorstCaseBenchmarks`, net11.0, ShortRun, one read of each document. Each cell is the mean time / bytes allocated. Every attack document is listed under its control, a document of the same shape and size that does not make the reader do the extra work. The "after" bytes are converted from the kilobytes BenchmarkDotNet printed.

| Test | Before | After |
| --- | --- | --- |
| 10 children of 1000 attributes with distinct names, 1000 namespaces of 4 KB (control) | 8,627.8 µs / 114201 B | 943.9 µs / 145592 B |
| The same, every attribute named `pN:x` | 370,903.5 µs / 118784 B | 926.6 µs / 145592 B |
| 200 children of 16 attributes with distinct names, 16 namespaces of 1 MB (control) | 606.5 µs / 949 B | 2,084.4 µs / 1 KB |
| The same, every attribute named `pN:x` | 643,349.9 µs / 0 B | 2,331.7 µs / 1 KB |
| 20 children of 1000 attributes using prefixes declared last of 16,000 (control) | 13,181.5 µs / 729137 B | 1,928.3 µs / 1252403 B |
| The same, using prefixes declared first, under 15,000 others | 399,888.8 µs / 733720 B | 2,243.0 µs / 1252362 B |
| 8000 namespace names written plainly (control) | 288.9 µs / 400937 B | 821.9 µs / 661975 B |
| The same names written with a character reference | 215,543.9 µs / 2914096 B | 3,941.7 µs / 3370557 B |
| 4000 bindings in scope and 2000 children, read in one block (control) | 128.0 µs / 237057 B | 310.1 µs / 366971 B |
| The same, read in 4 KB blocks | 33,549.2 µs / 3250438 B | 3,207.4 µs / 4972913 B |

Decoded names still cost more than plain ones because decoding and keeping a copy is real work that a slice does not do; that cost is now linear. Reading in blocks still costs about ten single reads: see below.

Some controls got slower. Each declaration now hashes its namespace name once, so documents that do little but declare pay for it (8000 plain names, 4000 bindings, sixteen 1 MB names). The index takes memory past 64 bindings in scope, which is where the extra bytes come from. The [optimization tables](23-optimization.md) are refreshed in the end-of-task benchmark run, not here.

`Utf8XmlReaderComplexityTests` holds each shape to a ratio at a smaller size, so the suite fails if any of these paths becomes quadratic again. Without the fix the ratios were 8.3×, 24.6×, 28.8× (bound 4) and 16.1× (bound 8, four times the input); with it every one is under its bound in Debug, Release and the coverage run. `Utf8XmlReaderNamespaceIndexTests` holds the new paths to the same names whole, split at every byte, and read ahead by a copy.

### What is not done

- **Resuming still pushes every binding in scope.** Each push is now constant, so a block costs time in proportion to the bindings in scope, and a document of only declarations read in small blocks still costs the declarations times the blocks. Making it constant means carrying the binding stack and its index in the state so the next reader shares them; that was not done in this change.

---

[Index](README.md) · [Previous: Alternatives](17-alternatives.md) · [Next: Operability](19-operability.md)
