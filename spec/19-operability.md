# Operability

Part of the [XmlEssentials spec](README.md).

## Observability

No `ILogger` in the runtime package. `XmlException` carries position and Path. Coverlet-equivalent quality bar is **MTP coverage + `dotcov check` on each named report** (fails below 100% line or 100% branch on that test library's production source).

## Rollout plan

1. PRs 1–4: reader/writer/DOM. **PRs 1–8 are done (uncommitted from 6 onward).** CI is the McpEssentials process (`pr-validation.yml`, `build-and-deploy.yml`, `publish-ci-build.yml`) plus named coverage files, `dotcov check` per file, and Native AOT, on Windows, Linux, and macOS ([testing](14-testing.md)).
2. PRs 5–10: serializer, source-gen, AOT, benches, docs. Line gate live from PR 2; branch gate at 100% since PR 4.
3. PR 11: freeze API baseline; confirm gate still fails below 100% line or branch.
4. **`-preview` after PR 11.** v1.0.0 when coverage, AOT smoke, docs, baseline are green.
5. Feature flag: `IsReflectionEnabledByDefault` only.
6. Consumers: Restier, PortableRest; EasyAF later.
7. Rollback: NuGet pin.

See [PR plan](22-pr-plan.md).

## Risks

| Risk | Severity | Mitigation |
| --- | --- | --- |
| Parser complexity | High | Frozen subset; PR 2a–2d |
| CS0104 | Medium | Docs; never `using System.Xml` in samples |
| BCL `[XmlInclude]` | Medium | XMLESS007 |
| Unwrapped empty vs null | Medium | Documented; prefer `[XmlArray]` |
| Coverage gate ignored by MTP | High | Exact CI: named `--coverage-output` per test host, then `dotcov check` on each file — not runsettings, not a merged `TestResults/` directory |
| Mapping drift | High | Shared tests both paths |
| Project / assembly names | Low | Canonical tree is `CloudNimble.XmlEssentials.*`; namespace is `CloudNimble.Text.Xml` |

---

[Index](README.md) · [Previous: Security](18-security.md) · [Next: Open questions](20-open-questions.md)
