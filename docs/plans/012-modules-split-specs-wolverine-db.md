# Plan 012: Modules, split specs/models, grouped controllers, Wolverine at the database level

> **Changed since (plan 013):** generated code has no `Modules/` folder; a module's features are grouped under
> `Features/{Module}/{Feature}/`. Wolverine's `AutoApplyTransactions` is gone: handlers own their context. There is no schema per
> module either: every entity's table is in the database's default schema (`public`), and
> only Wolverine's own message tables have one, `wolverine`.

- **Status:** Done
- **Complexity:** L (model schema change, `Core/Generation/` change, both adapters, three persistence providers, adapter × persistence integration)
- **Author:** Claude (2026-12-22)
- **Date started:** 2026-12-22
- **Checklist used:** `docs/workflow/checklists/template-change.md` (controller templates)

## Summary

ArchitectLuna is to become the framework all new services are generated with, and four things
stop it from scaling past toy samples:

1. **Everything is one domain.** Every entity of every feature lands in one flat `Domain/Entities`
   folder and namespace, and every route sits directly under `/api`. After this change a feature
   can belong to a **module** (a bounded context): its code goes under `Modules/{Module}/` in every
   project with a `.Modules.{Module}` namespace, its routes under `/api/{module}/...`, and (EF Core)
   its tables in a database schema of its own.
2. **One controller per operation.** `apiStyle: controllers` produced `CreateInvoiceController`,
   `GetInvoiceByIdController`, ... After this change there is **one controller per route group**
   (`InvoicesController` holds exactly the `/api/.../invoices` endpoints, `LineItemsController`
   the `/api/.../invoices/line-items` ones).
3. **One YAML file for everything.** The spec and `.architect/model.yaml` both grow without bound.
   After this change a spec can `include:` other files/folders (one feature per file), and the
   internal model is stored as `model.yaml` (settings) plus one file per feature under
   `.architect/features/`.
4. **Wolverine is only a mediator.** A Wolverine project on Postgres/SQL Server/Marten never used
   Wolverine's persistence integration. After this change Wolverine + a database provider wires
   Wolverine's durable message storage in that database, its transactional middleware
   (`AutoApplyTransactions`) and, for EF Core, `UseEntityFrameworkCoreTransactions()`; for Marten,
   `IntegrateWithWolverine()`.

Plus realistic multi-module, multi-file samples that exercise all of it.

## Spec format additions

```yaml
# samples/commerce/solution.yaml
solution: Commerce
adapter: wolverine
persistence: efcore-postgres
include:
  - modules            # a folder: every *.yaml/*.yml under it, recursively, sorted by path
  - extra/feature.yaml # or a single file
features: []           # inline features still allowed (may carry module:)
```

```yaml
# samples/commerce/modules/billing/invoices.yaml — one feature per included file
module: Billing        # optional; omitted = no module (today's layout)
name: Invoices
entities: [...]
commands: [...]
queries: [...]
```

Errors in included files are prefixed with the file path relative to the root spec.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `Model/FeatureModel.Module` (nullable). `Generation/ProjectTarget.ForModule`. `Naming/RouteInference`: module route prefix + `ControllerName`. `Validation/ModelValidator`: module must be an identifier; entity names unique solution-wide (one DbContext / one store). `Yaml/ModelSerializer.Load/Save`: split storage, still reads old single-file models. `Spec/*`: `include`, `module`, diff keyed on module+feature, export writes `module`. `Generation/GenerationContext.MessagingIntegration` (adapter-neutral flag) |
| `ArchitectLuna.Templates` | `CommandController.cs.sbn`/`QueryController.cs.sbn`: `partial` class without class attributes, action named after the operation. New `ControllerShell.cs.sbn` (`[ApiController] sealed partial class`). Render models gain nothing new beyond the shell model |
| `ArchitectLuna.Adapters.Mediator` / `.Wolverine` | `SlicePaths` use module-scoped targets; controllers go to `Controllers/{ControllerName}/`, shared namespace, plus the shell file. Identical in both (parity) |
| `ArchitectLuna.Persistence.EfCore` | Entity/config paths + namespaces per module, DbContext usings per module namespace, `ToTable(name, schema)` for module entities. Wolverine integration: nothing in the provider (it's all Wolverine options in Program.cs) |
| `ArchitectLuna.Persistence.Marten` | Document paths/namespaces per module; `IntegrateWithWolverine()` when `context.MessagingIntegration` is set |
| `ArchitectLuna.Persistence.InMemory` | Entity paths/namespaces per module |
| `ArchitectLuna.Cli` | `ProgramCsBuilder`: Wolverine durable storage + transactions per provider. `SolutionScaffolder`/`TargetFrameworks`: integration package pins. `GenerationRunner`: passes the integration flag; counts distinct files |
| `ArchitectLuna.Ui` | Unaffected (reads/writes through `ModelSerializer`, so split storage works transparently). No module picker — gap recorded |
| Tests | Core: split storage round trip + legacy read, spec include/module loading and errors, module routes/controller names, validator. Template: module paths, grouped controllers. E2E: multi-module multi-file sample applied and built for Mediator and Wolverine |
| Docs | README spec section, ARCHITECTURE, ROADMAP, samples README |

## Design decisions

- **Module = a property of a feature, not a new nesting level in the model.** `FeatureModel.Module`
  keeps every existing API (`model.Features`, `ModelEditor`, generators' `FeatureModel`
  parameters) working; generators scope paths with `target.ForModule(feature.Module)`. No module
  = byte-for-byte today's output. Rejected: `ArchitectModel.Modules[].Features[]` — touches every
  caller for no extra expressiveness.
- **Modules live inside the existing projects (`Modules/{Module}/` folders), not separate
  .csproj sets.** Same build/scaffold graph, namespace isolation, one host. Separate projects per
  module are a follow-up if a team needs compile-time isolation.
- **One DbContext (one Marten store), a database schema per module.** One `DbContext` per module
  was the alternative, but `EnsureCreated` does nothing once *any* table exists in the database,
  so the second context's tables would never be created and the runnable-persistence guarantee
  (plan 003) would break. Schema-per-module gives data separation without that. Consequence:
  entity names stay unique solution-wide (validated).
- **Feature names stay unique solution-wide** (already validated) so `.architect/features/` file
  names, `{Feature}Controller` names and `SpecDiff` stay unambiguous.
- **Grouped controllers via `partial` classes.** Generation stays one-operation-at-a-time (no
  new adapter seam method): each operation emits a `partial` part with one action named after the
  operation, and also the controller shell (`[ApiController] public sealed partial class X :
  ControllerBase {}`) — every part of a group emits the identical shell at the same path, which
  the writer simply writes again. Controller = route group: the feature's primary entity, bespoke
  and explicitly-routed operations → `{Feature}Controller`; a later entity →
  `{PluralEntity}Controller`. *(Revised during implementation, at Martin's request:)* routing is
  the standard ASP.NET shape — the shell carries `[Route("api/{module}/[controller]")]` (a later
  entity: `api/{module}/{feature}/[controller]`), actions carry only their own segment
  (`[HttpPut("{id}")]`, nothing for the base route), and the dispatcher is constructor-injected in
  the shell. A generated `KebabCaseRouteTransformer` (registered via
  `RouteTokenTransformerConvention`) makes `[controller]` expand to exactly the segment
  `RouteInference` uses, so the URL surface is still identical to Minimal API.
- **Health probes by default** *(added during implementation)*: `/health/live` (only a
  "self" check), `/health/ready` + `/health/startup` (dependency checks), `/health` alias, JSON
  bodies; non-root image. No deployment files: a Kubernetes manifest was generated at first and
  removed, because teams deploy in different ways (Container Apps, for one).
- **Split model storage keyed by feature, read-compatible.** `model.yaml` keeps settings with
  `features: []`; each feature is `.architect/features/[{module}/]{Feature}.yaml`. Load merges
  them sorted by path; a legacy model.yaml with inline features still loads and is migrated on the
  next save. Stale feature files are deleted on save. Feature order across files becomes
  path-sorted — nothing in generation depends on cross-feature order.
- **`include:` takes files and folders, not globs.** A folder means every YAML file under it.
  Covers "one file per feature" with no globbing dependency.
- **Wolverine database integration lives where both names are known.** Core gets one
  adapter-neutral `GenerationContext.MessagingIntegration` flag (true when the adapter is
  `wolverine` and persistence is a real database); the CLI decides it. Program.cs (CLI) adds
  `PersistMessagesWithPostgresql`/`PersistMessagesWithSqlServer` (EF Core) +
  `UseEntityFrameworkCoreTransactions()` + `Policies.AutoApplyTransactions()`; Marten's generated
  `AddPersistence` chains `.IntegrateWithWolverine()` (its storage comes with it). Handler bodies
  keep their explicit `SaveChangesAsync`/`SaveChanges` — inside Wolverine's transaction they
  commit atomically with the outbox; making them middleware-only would need adapter knowledge in
  the persistence provider.
- **`spec export` stays a single file** (now with `module:`). Splitting an export into files is a
  follow-up.

## Invariant check

- [x] Adapter parity preserved — module paths and grouped controllers implemented identically in
      both adapters, routes from shared `RouteInference`. Wolverine-at-the-db-level is by
      definition Wolverine-only (Mediator has no persistence integration); the HTTP surface is
      unchanged.
- [x] Core stays framework-free — `MessagingIntegration` is a bool; the word "wolverine" only
      appears in the CLI and the Marten provider's emitted code string.
- [x] Adapters do no file I/O.
- [x] Protected regions survive — controllers carry no regions; handler files only move when a
      feature gains a module (a module change is a remove+add, see SpecDiff).
- [x] `HandlerBinding` single dependency — unchanged.
- [x] Template gotchas — new `ControllerShell.cs.sbn` embedded with `WithCulture="false"`.

## Steps

1. **Split model storage** — `Core/Yaml/ModelSerializer.cs` — verify: Core tests (round trip, legacy read, stale file removal).
2. **Module on the model + validation** — `Core/Model/FeatureModel.cs`, `Core/Validation/ModelValidator.cs`, `Core/Editing/ModelEditor.cs` — verify: Core tests.
3. **Spec: `module` + `include`** — `Core/Spec/SolutionSpec.cs`, `SpecLoader.cs`, `SpecModelBuilder.cs`, `SpecDiff.cs`, `SpecExporter.cs`, `SpecWriter.cs` — verify: Core spec tests.
4. **Module-scoped generation** — `Core/Generation/ProjectTarget.cs`, `Core/Naming/RouteInference.cs`, both adapters, three providers — verify: Template tests.
5. **Grouped controllers** — templates + both adapters — verify: Template tests, E2E controllers build.
6. **Wolverine at the database level** — `GenerationContext`, `ProgramCsBuilder`, `SolutionScaffolder`, `TargetFrameworks`, Marten provider, `GenerationRunner` — verify: E2E build of wolverine × efcore-postgres / marten.
7. **Complex samples + E2E** — `samples/commerce/**`, `samples/clinic/**`, `EndToEnd.Tests/SpecApplyTests.cs` — verify: `dotnet test ArchitectLuna.slnx`.
8. **Docs** — README, ARCHITECTURE, ROADMAP, this plan's Outcome.

## Test plan

- Core: `ModelSerializer` split save/load, legacy single-file load, stale-file deletion; spec
  include of a folder and a file, missing include, errors prefixed by file, `module` validation;
  module route prefix and controller names; validator duplicate entity across features.
- Template: module paths/namespaces in both layouts; controllers grouped (one shell per group,
  partial parts, unique action names).
- E2E: the commerce sample (multi-module, multi-file, Wolverine + EF Core Postgres, controllers,
  Clean Architecture) and the clinic sample (Mediator + in-memory, minimal API, vertical slice)
  applied and built; existing matrix tests keep covering module-less output.

## Out of scope

- Separate projects per module; one DbContext per module.
- Module support in the `add` CLI verbs and the UI (spec only for now).
- `spec export` into multiple files.
- Wolverine outbox-driven messaging between modules (events/cascading messages).

## Outcome

Delivered 2026-12-22 and merged with master's AI-native CLI and MCP server. What differs from the
design above:

- **Controllers are one plain file per route group**, not partial classes. Master had meanwhile
  introduced a single-file controller generator (plan 010); it is now called once per route group,
  so the shell template and the per-action parts are gone. Files sit in `Features/{Feature}/`.
- **`include:` entries must stay inside the spec's folder**, because the MCP server's workspace guard
  only checks the root spec's path.
- **This plan was 008** until the merge; master already used that number.
- The MCP server serves each sample folder as one self-contained spec.
