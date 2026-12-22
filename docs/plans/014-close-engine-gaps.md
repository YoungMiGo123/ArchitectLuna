# Plan 014: Close nine engine gaps

- **Status:** Done
- **Complexity:** L (Core generation, model and spec schema, adapter × persistence matrix)
- **Author:** Claude Opus 5.6
- **Date started:** 2026-12-22
- **Checklist used:** [template-change](../workflow/checklists/template-change.md)

## Summary

Nine gaps found by generating and extending a real solution with 0.1.4. After this change a bespoke
command or query can be written entirely inside its protected region (storage, usings and services
included), a query can declare what it returns, required dates are validated, state fields and links
between entities can be declared in the spec, two solutions can run at once, and the reports and
generated tests stop saying things that aren't so. All nine were still present at `a7feea9`.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `IPersistenceGenerator.BindBespokeHandler`; `GenerationContext.Entities`; `FieldModel.ReadOnly`/`References`; `QueryModel.Returns`; spec keys through loader, schema, writer, export, builder and diff; validation; default date rules |
| `ArchitectLuna.Templates` | Handler templates (extra regions for bespoke handlers), `CommandEndpoint` (no-body create), `FeatureController` |
| Both adapters | Bespoke binding, no-body commands, route + paging parameters in controllers |
| Persistence providers | Bespoke binding, read-only fields, link checks; EF Core foreign key |
| `ArchitectLuna.Cli` | Ports, health test, `handlersToWrite`, `spec init`, guide |
| `ArchitectLuna.Mcp` | Tool descriptions; everything else comes through the CLI's own reports |
| `ArchitectLuna.Ui` | Unaffected (new model properties are optional) |
| Tests, docs, samples | New tests per gap; `clinic-booking` uses every new key |

## Design decisions

1. **The opening line of a bespoke handler is part of its stub, inside the region.** CRUD handlers
   open their session above the region. Doing that for bespoke handlers would add a second
   `var session` to a region that already opens its own (a compile error), so existing regions keep
   exactly what they have and only untouched stubs get the new line. Rejected: detecting name
   clashes in the merger.
2. **One more region in bespoke handlers: `services`.** `HandlerBinding` still injects at most one
   dependency. The region holds the constructor and fields (Mediator) or the extra
   parameters (Wolverine): each framework's normal way to take a service. CRUD handlers don't get
   them, to keep their files small. There is no region for usings: `dotnet format` sorts usings
   across the markers and breaks it (tried). A `global using` in a file of your own does the job.
3. **Usings of a stub are wrapped in `#pragma warning disable IDE0005`,** because `dotnet format`
   runs after every apply and would remove the ones the stub doesn't use yet.
4. **`GenerationContext.Entities`** carries every entity in the solution. Bespoke stubs need to know
   whether the entity namespace exists; link checks need to know whether the target soft-deletes.
5. **`returns: Entity` is stored by name as well as expanded** (`Returns` + `ResultFields`), so the
   result follows the entity and `spec export` gives back what was written.
6. **`readOnly` and `references` are for entity fields only.** On a command field they would do
   nothing, so they are errors there; so are rules on a read-only field.
7. **A missing link target is a 400** (`Error.Validation`): the request is wrong, the URL isn't.
   EF Core also gets a real foreign key (`Restrict`). Deleting a row others still point to is then
   refused with 409 by the Delete handler, in every provider, instead of failing in the database.
   Marten gets the check but no foreign key: it needs a duplicated column on existing tables.
8. **Ports come from a hash of the solution name,** like the dashboard's already do. No spec key.
   The files that hold them are only written when a solution is created, so existing ones keep theirs.
9. **The health test skips itself** through a `FactAttribute` that probes the development database.
   No new package, no container start; xUnit reports it as skipped. Rejected: Testcontainers.
10. **A command has a body only if it has fields for one.**

## Invariant check

- [x] Adapter parity preserved
- [x] Core stays framework-free
- [x] Adapters do no file I/O
- [x] Protected regions survive regeneration (decision 1)
- [x] `HandlerBinding` single-dependency cap respected (decision 2)
- [x] Template gotchas handled (no new `.sbn`; async handlers; Wolverine `CancellationToken`)

## Steps

One commit per gap, in the order of the brief, each with a failing test first: 1 bespoke storage,
2 query results, 3 date rules, 4 read-only fields, 5 links, 6 ports, 7 health test,
8 `handlersToWrite`, 9 no-body commands. Then samples, docs and the live check.

## Test plan

- Core: loader, schema, export and `model.yaml` round trips, diff, validation, default rules.
- Template: output for both adapters × every provider × both layouts, both API styles.
- End-to-end: build a solution with all features and hand-written regions, apply twice.
- Live: Wolverine + Marten against a throwaway PostgreSQL; Mediator + EF Core build.

## Out of scope

Navigation properties and nested resources; cascade deletes; `add query`/`add field` flags for the
new keys (the spec is the way to use them); ports as a spec setting.

## Outcome (fill in at delivery)

| Gap | Commit | New syntax |
|---|---|---|
| 1 Storage in bespoke handlers | `f312911` | none (a `services` region) |
| 2 Query results | `bb60910` | `returns: Booking` or `returns: [Total: long]`, `collection`, `paged` |
| 3 Required dates | `778dd71` | none |
| 4 Read-only fields | `f542aa9` | `readOnly: true` |
| 5 Links | `8450b8d` | `references: Customer` |
| 6 Local ports | `3dc5dee` | none |
| 7 Health test | `e0f3286` | none |
| 8 `handlersToWrite` | `ea8db4d` | none |
| 9 Commands without fields | `79f0933` | none |
| 10 Versioned routes (added later) | `3de496c` | `apiVersion: 2`, or `none` |

Known limits: Marten checks a link but has no foreign key; the ports have no spec key; CRUD handlers have
no `services` region; only one version of an operation exists at a time; SQL Server was built, never run.
