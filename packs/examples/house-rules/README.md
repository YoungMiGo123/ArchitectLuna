# Example pack: house rules

A small pack that shows the three things a pack can do (see [docs/packs.md](../../../docs/packs.md)):

- **Replaces** the built-in validator template (`shared/validator`): validators stop at the first
  failing rule per property.
- **Fills hooks**: a trace span (`System.Diagnostics.ActivitySource`) in every handler
  (`handler.members`, `handler.before-body`), and a name on every Minimal API endpoint
  (`endpoint.metadata`).
- **Adds files**: an `<Entity>AuditEntry` record per entity in the Domain project (option
  `auditLog`, default true), and `docs/house-rules.md` once, which is the team's after that.

Use it from a folder:

```yaml
packs:
  - source: ../packs/examples/house-rules      # relative to your spec
    options: { auditLog: true }
```

Or zip it and use it from a URL:

```bash
architect-luna packs pack packs/examples/house-rules --output dist
```

```yaml
packs:
  - source: https://<your host>/examples-house-rules-1.0.0.zip
    sha256: <the SHA-256 'packs pack' printed>
```

`tests/ArchitectLuna.EndToEnd.Tests/PackApplyEndToEndTests.cs` applies it with both adapters and
builds the result.
