# Plan 013: DbContext factories, entity behaviour interfaces, always-formatted output

- **Status:** Done
- **Complexity:** L (changes `HandlerBinding`, all three persistence providers and the model schema)
- **Date started:** 2026-12-22
- **Checklist used:** none

## Summary

Generated handlers no longer receive a live `DbContext`. They get a factory and open a short-lived
context that always carries the request context, so every write records who did it and the request's
correlation id. The `BaseEntity` class is replaced by small interfaces an entity picks from. Connection
strings come from the environment. Output is always linted. Also in this change: no ServiceDefaults
project and no `Modules/` folders (see the notes in plans 011 and 012).

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `EntityModel.Behaviours`, `EntityBehaviours`, `EntityFiles` (interfaces, stamping, entity class), `HandlerBinding.Open`, spec key `behaviours` (loader, writer, exporter, diff, schema), validator |
| `ArchitectLuna.Templates` | `Handler` templates open the context above the region; controllers use a `_field`; no stray blank lines |
| `ArchitectLuna.Adapters.Mediator` / `.Wolverine` | pass `Open`; Wolverine handlers get `[NonTransactional]` when Wolverine uses the app's database |
| `ArchitectLuna.Persistence.*` | factory registration, stamping on save, soft delete |
| `ArchitectLuna.Cli` | telemetry extension, `.editorconfig` rules, connection strings, AppHost password, unwrapped piped output |
| `ArchitectLuna.Mcp` | `apply` formats by default |

## Design decisions

- **The context is opened above the protected region, in a local still called `dbContext`** (`session`,
  `store`). Bodies stay the same, so hand-written ones in existing solutions keep compiling.
- **EF Core's own `IDbContextFactory<T>`**, registered scoped because the context's constructor takes the
  scoped `IUserContext`. Clean Architecture needs one interface of its own, since Application can't name
  Infrastructure's context.
- **`IUserContext` is the request context** (user and correlation id). It was already there; a second
  abstraction would duplicate it. Outside a request it falls back to the current trace id.
- **Interfaces are emitted by the persistence provider on every `generate`**, not once at scaffold, so
  existing solutions get them.
- **`softDelete` is opt-in**: it changes what `DELETE` does. The old `IsDeleted` column was never used.
- **A field that a behaviour already provides is a validation error**, not a silent merge.
- **Wolverine:** its EF Core middleware refuses to start when a handler depends on a DbContext factory
  (found by running a sample; it compiles fine). `[NonTransactional]` is its documented opt-out. The cost:
  a handler that saves *and* publishes must enlist its context with `IDbContextOutbox`/`IMartenOutbox`.
- **`dotnet format` stays the formatter**, with real rules in `.editorconfig`. Rejected: a second one.
- **`docker-compose.yml` keeps its development password** (the user's call); the app's code and settings
  hold none.

## Invariant check

- [x] Adapter parity preserved (same HTTP surface; `HttpSurface` tests)
- [x] Core stays framework-free
- [x] Adapters do no file I/O
- [x] Protected regions survive regeneration
- [x] `HandlerBinding` single-dependency cap respected
- [x] Template gotchas handled

## Upgrading an existing solution

Scaffolded files are not rewritten. After re-applying the spec: delete `opts.Policies.AutoApplyTransactions();`
from a Wolverine solution's `Program.cs`, and add a migration for `CorrelationId` (and the dropped
`IsDeleted`), or recreate a development database.

## Test plan

- `EntityBehaviourAndFactoryTests`: every adapter × provider × layout takes a factory, never says `this.`, has
  no stray blank lines; behaviours round-trip through the spec and model.
- End-to-end suite (builds every combination and sample).
- Manual, against PostgreSQL 16: `commerce` and `helpdesk` (Wolverine, EF Core) and `support-desk` (Mediator,
  Marten): create, update, delete, soft delete, audit columns, and 60 parallel requests each keeping their
  own correlation id. `dotnet format --verify-no-changes` is clean on four samples.

## Out of scope

Converting existing databases; choosing behaviours through `add entity` (use the spec).
