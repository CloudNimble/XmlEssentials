# Security & privacy considerations

Part of the [XmlEssentials spec](README.md).

| Threat | Severity | Mitigation |
| --- | --- | --- |
| XXE / external entity | **Critical** | DTD is a hard error. No entity resolver, no network fetch, no file fetch. |
| Billion laughs (entity expansion) | **Critical** | No general entities. Five predefined only. |
| Deeply nested elements | High | `MaxDepth` default 64. `0` means default, not unlimited. |
| Attribute / name / text bombs | High | `MaxAttributeCount` (includes xmlns*), `MaxNameByteCount`, `MaxTextByteCount` (text, CDATA, attribute values, processing instruction data), `MaxCommentByteCount`. `0` on these means table default. |
| Unbounded stream deserialize | High | `MaxDocumentByteCount` `0` = unbounded **by choice**. When set, enforce **while** buffering, not after. Callers who leave 0 accept memory DoS. |
| Quadratic well-formedness | Medium | Namespace stack is O(depth × decls); skip-validation writer path documented as unsafe for untrusted output. |
| SSRF via `xsi:schemaLocation` | Low | We do not fetch schemas. Attribute is data. |
| Sensitive data in XML | Medium | Library does not log payload values. Callers' problem. |
| HashDoS on extension data keys | Low | `XmlName` dictionary uses ordinal string hash (framework). |

No authentication, no PII store, no telemetry. Schema files are compile-time AdditionalFiles only; the generator must not fetch URLs. `<!DOCTYPE` in instance **or** schema documents is `XmlException` / XMLESS8000. `WriteRawValue(..., skipInputValidation: true)` is the unsafe hatch; document it as "do not use on untrusted input".

Privacy: none. The library does not phone home.

DoS limits: [XML fidelity](02-xml-fidelity.md#dos-limits-defaults). DTD rejection: [XML fidelity](02-xml-fidelity.md#rejected-constructs-errors-not-silent-skip).

---

[Index](README.md) · [Previous: Alternatives](17-alternatives.md) · [Next: Operability](19-operability.md)
