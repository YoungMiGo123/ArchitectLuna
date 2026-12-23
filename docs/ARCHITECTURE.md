# Architecture

## Pipeline

```
spec file (apply) ─▶ SpecLoader → SpecModelBuilder (via ModelEditor) ─┐
                                                                       ▼
.architect/model.yaml → ArchitectModel (IR) → validate → IFrameworkAdapter + IPersistenceGenerator
  → Scriban render → protected-region merge against existing files → write → .architect/manifest.json
```

1. **Intent Model** — `.architect/model.yaml`, a small YAML document: solution name, root
   namespace, chosen adapter, and a list of features. Each feature holds entities, commands, and
   queries. It is hand-edited indirectly, through the `add feature` / `add entity` / `add crud` /
   `add command` / `add query` CLI commands — see `ArchitectLuna.Core/Model/*.cs`. All mutations
   go through `ModelEditor` (`ArchitectLuna.Core/Editing/ModelEditor.cs`), which owns the
   ordering/duplicate rules (feature before entity, entity before CRUD, bespoke commands/queries
   allowed without an entity, duplicates rejected without partial mutation) so the CLI and UI are
   thin presenters and the rules are unit-testable in one place.

   **Spec files** (`architect-luna apply`, plan 007) are the human-facing alternative to the
   command chain: `Core/Spec/SpecLoader` reads the YAML (line-aware errors, unknown keys
   rejected), `SpecModelBuilder` replays it onto an empty model through the same `ModelEditor`
   calls, `SpecDiff` compares it with the current model on re-apply, and `SpecExporter`/`SpecWriter`
   go the other way (`spec export`). `Cli/Scaffolding/SpecApplier` orchestrates: scaffold on the
   first run, refuse scaffold-fixed setting changes and (unless `--allow-removals`) removals, then
   run the normal `GenerationRunner`, which can prune files the model no longer produces
   (`Core/Manifest/ManifestPruner`, backing up hand-edited ones to `.architect/removed/`).
   The manifest also keeps a `FileFingerprint` per generated file, taken after `dotnet format` and blind to
   region contents and formatting. `Core/Manifest/HandEdits` uses it to spot edits that a run would
   overwrite, and copies those files to `.architect/overwritten/` first. A file without a fingerprint
   (older manifest) is never reported; it gets one on the next run.
   `Core/Spec/SpecDefinition` is the one list of spec keys (with descriptions): the loader takes its
   allowed keys from it and `SpecSchema` builds the JSON Schema (`schema/`) from it, so they can't
   drift; loader errors are `SpecDiagnostic`s (code, path, line, column, suggestion) that
   `validate`/`plan`/`apply --json` report as is (plan 008).
2. **Entity → CRUD synthesis** — `add entity` is the primary way commands/queries get created.
   `CrudSynthesizer` (`ArchitectLuna.Core/Model/CrudSynthesizer.cs`) expands one `EntityModel`
   into the standard Create/Update/Delete commands and GetById/GetAll queries, so the model is
   built outward from entities rather than assembled command-by-command. `add crud` re-synthesizes
   missing operations for an existing entity; `add command`/`add query` remain available for
   anything a standard CRUD shape doesn't cover.
3. **Validation** — `ModelValidator` checks the model before generation (known adapter, no
   duplicate feature/command/query/field names) and fails fast with a readable error list.
4. **Adapter dispatch** — `IFrameworkAdapter` (`ArchitectLuna.Core/Generation/IFrameworkAdapter.cs`)
   is the single seam between "what the model says" and "what code gets written." `MediatorAdapter`
   and `WolverineAdapter` both implement it. Given a `FeatureModel` + `CommandModel`/`QueryModel`,
   an adapter returns a list of `GeneratedFile` (relative path + rendered content) — it does no
   file I/O itself. Per operation, an adapter emits the message record, the `{Op}Result` record,
   the handler (returning `Result<{Op}Result>`), the FluentValidation validator (body-carrying
   commands only), `{Op}Request`/`{Op}Response` DTOs (to a `Contracts/` subfolder of the owning
   operation's own Application slice — never a separate project, see the Layout section below),
   explicit extension-method mappings (`{Op}Mappings`), and the endpoint. Endpoints translate a failed
   result via the scaffolded `ResultHttpExtensions.ToProblem()` and map success to 201 (Create),
   200 (Update/queries), or 204 (Delete).
5. **Route inference** — `RouteInference` (`ArchitectLuna.Core/Naming/RouteInference.cs`) is
   shared by both adapters so the same model always produces the same route shape regardless of
   `--adapter`: `POST /api/v1/{feature}` for Create, `PUT`/`DELETE /api/v1/{feature}/{id}` for
   Update/Delete, `GET /api/v1/{feature}/{id}` for a single-id-param query, `GET /api/v1/{feature}` for
   a zero-param (list) query. That's the feature's first entity; later entities in the same
   feature nest as `/api/v1/{feature}/{entity-plural}[/{id}]`, and bespoke (non-entity) operations in
   a feature with entities add their own kebab name (`PUT /api/v1/{feature}/{id}/{name}`).
   `RouteInference.FindCollisions` (run by `ModelValidator`) turns any remaining same
   method + route pair into a validation error before generation.
6. **Templates** — `.sbn` (Scriban) files embedded as resources in `ArchitectLuna.Templates`.
   `Templates/Mediator` and `Templates/Wolverine` hold the framework-specific pieces (the message
   record's base interface, the handler shape); `Templates/Shared` holds the command/query
   endpoint and the FluentValidation validator — both adapters render endpoints through the exact
   same templates, so the generated HTTP surface (minimal-API `IEndpointDefinition` mapping, verbs,
   route binding) is identical no matter which adapter produced it. Only the injected dispatcher
   (`ISender` vs `IMessageBus`) and the handler internals differ.
7. **Protected-region merge** — `ProtectedRegionMerger` scans an existing file for
   `// <architect:region name="...">...// </architect:region>` blocks and splices their content
   into the freshly rendered file before writing, so hand-written logic inside a handler body
   survives regeneration even as the surrounding scaffolding (usings, class name, signature)
   stays in sync with the model.
8. **Persistence binding** — before rendering a command/query's Handler file, the adapter asks the
   configured `IPersistenceGenerator` (`ArchitectLuna.Core/Generation/IPersistenceGenerator.cs`)
   for a `HandlerBinding`: the body statements plus at most one dependency to inject (a DbContext,
   a session factory, etc — see `HandlerBinding.cs`'s doc comment for why it's capped at one).
   `NullPersistenceGenerator` (selected by `--persistence none`) returns the original
   `throw new NotImplementedException();` placeholder unchanged, so that choice stays fully
   backward compatible; `new api` defaults to `--persistence in-memory` instead, so a freshly
   scaffolded solution has real handler bodies out of the box. A provider also gets two
   file-generation hooks: `GenerateEntityPersistence`
   (once per entity — a domain class, an EF `IEntityTypeConfiguration<T>`, etc.) and
   `GenerateSolutionPersistence` (once per `generate` run, given every entity across every
   feature — for a DbContext that needs one `DbSet<T>` per entity; providers with nothing
   solution-level to emit, like Marten, return an empty list).
9. **Write + manifest** — `FileWriter` performs the merge-then-write for each `GeneratedFile` and
   records every path ever generated in `.architect/manifest.json`, laying groundwork for future
   cleanup tooling (e.g. detecting files that used to be generated but no longer are).

## Layout: `GenerationContext` and the vertical-slice/Clean-Architecture split

`GenerationContext` (`ArchitectLuna.Core/Generation/GenerationContext.cs`) is the seam that lets one
model produce either output shape. It carries four independent `ProjectTarget`s (project root path +
namespace) — `Api`, `Application`, `Domain`, `Infrastructure` — instead of a single project root.
Adapters and persistence generators never branch on layout directly; they always ask "where does
the Application target live" and get the right answer. There is no `Contracts` target: per
docs/requirements/003-improvements.md §2.2-2.3, Request/Response DTOs live under a `Contracts/`
subfolder of the owning operation's own Application slice
(`Application/Features/{Feature}/{Op}/Contracts/`) in both layouts — each adapter's `SlicePaths`
helper derives that path from `Application` itself, so it never needed to be a distinct project.

- **`GenerationContext.ForVerticalSlice`** collapses everything into one physical project:
  `Api`/`Application` resolve to the Api project root; `Domain`/`Infrastructure` both resolve to a
  `Persistence` sub-namespace/folder inside it.
- **`GenerationContext.ForCleanArchitecture`** points each target at a genuinely separate project
  (`src/{Solution}.Api`, `.Application`, `.Domain`, `.Infrastructure`), dependency rule pointing
  inward: entities go to Domain, messages/handlers/validators/mappings/Contracts DTOs to
  Application, EF configs/DbContext to Infrastructure, endpoints stay in Api (which references
  Application's Contracts types, never defines its own).

`GenerationContext.HasSeparateInfrastructure` (true only for Clean Architecture) is the signal EF
Core's persistence generator uses to avoid an illegal `Application → Infrastructure` project
reference: when true, it emits an `I{Solution}DbContext` interface *in Application* (owning the
abstraction, per the Dependency Inversion Principle) with a `DbSet<T>` per entity, and the concrete
`DbContext` *in Infrastructure* implements it. Handlers depend on the interface; the generated
`AddInfrastructure` extension wires the concrete type to it with
`AddScoped<IFooDbContext>(sp => sp.GetRequiredService<FooDbContext>())`. For vertical slice, where
there's only one project anyway, this indirection is skipped entirely — handlers depend on the
concrete `DbContext` directly, exactly as before this abstraction existed.

One consequence worth knowing: a **freshly scaffolded solution must compile before the first
`generate` run**, but the generated `AddInfrastructure` already references the DbContext type as
soon as EF Core persistence is configured. `SolutionScaffolder` handles this by calling
`IPersistenceGenerator.GenerateSolutionPersistence` at scaffold time too, with zero entities — EF
Core's implementation always emits the DbContext (with zero `DbSet`s, and no `using` for an
`Entities` namespace nothing has populated yet, which would otherwise be a compile error) rather
than early-returning when there's nothing to generate yet. `generate` re-renders it with real
`DbSet`s once entities exist.

`ArchitectLuna.Cli/Scaffolding` mirrors this split: `SolutionScaffolder` orchestrates either
`ScaffoldVerticalSlice` or `ScaffoldCleanArchitecture`; `ProjectFiles`, `ProgramCsBuilder`,
`FoundationFiles`, `InfrastructureFiles`, and `TestProjectScaffolder` hold the shared,
layout-agnostic pieces (csproj/`Directory.Build.props` content, `Program.cs`, the production
foundation, Dockerfile/docker-compose/appsettings/launchSettings/docs/.editorconfig, xUnit test
projects) so neither layout duplicates them.

## The production foundation and the clean-startup contract

`FoundationFiles` (`ArchitectLuna.Cli/Scaffolding/FoundationFiles.cs`) builds every scaffold-time
foundation file as a pure function from `GenerationContext` (+ adapter/persistence choice) to
`GeneratedFile` records — which is what lets `ArchitectLuna.Template.Tests` verify the whole
foundation with zero file/process I/O. It emits, per project target: the Result pattern
(`Result`/`Result<T>`/`Error`+`ErrorType`/`ValidationError`/`PagedResult<T>`) and the
`IUserContext`/`IDateTimeProvider` abstractions into Application; entity behaviour interfaces (`EntityFiles`, emitted by the persistence provider) into Domain;
`SystemDateTimeProvider` and the `AddInfrastructure` extension into Infrastructure; and the HTTP
concerns into Api (`IEndpointDefinition`, exception + correlation-ID middleware,
`ResultHttpExtensions.ToProblem()`, `HttpUserContext`, and the `AddApi`/`UseApiMiddleware`/
`MapApiEndpoints`/`UseApiLogging` extensions).

`Program.cs` (built by `ProgramCsBuilder`) is only ever the required clean shape — `UseApiLogging`,
`AddApi`/`AddApplication`/`AddInfrastructure`, `UseApiMiddleware`, `MapApiEndpoints` — and is
scaffold-time-only, never regenerated per feature. The one adapter-specific deviation: Wolverine's
handler discovery is an `IHostBuilder` concern, so Wolverine solutions carry one extra
`builder.Host.UseWolverine(opts => { … })` block. Two settings matter there:
`opts.UseRuntimeCompilation()` (core WolverineFx stopped shipping the runtime compiler, so without
it — and the `WolverineFx.RuntimeCompilation` package the adapter requires — a generated app
compiles fine but throws at startup) and `opts.ServiceLocationPolicy = ServiceLocationPolicy.
AlwaysAllowed` (Wolverine 6 otherwise refuses to service-locate a handler's injected
`DbContext`/`IDocumentSession` from the DI scope and throws at the first message — this keeps the
messaging and persistence seams orthogonal without an integration package).

## Persistence registration, schema, and health (the `AddPersistence` seam)

`Program.cs`/`AddInfrastructure` never contain per-provider registration. Instead each
`IPersistenceGenerator` emits a `PersistenceRegistration.cs` — a static
`AddPersistence(this IServiceCollection, IConfiguration)` — from `GenerateSolutionPersistence`,
regenerated on every `generate` with the full entity list (and emitted at scaffold time with zero
entities, like the DbContext). The foundation-owned `AddInfrastructure` just calls
`services.AddPersistence(configuration)`. Giving the provider whole-model visibility at
registration time is what lets **Marten** register each generated document type
(`RegisterDocumentType<T>`). The schema belongs to the runnable `{Solution}.Migrations` project
(`MigrationsFiles`, written once at scaffold time; docs/plans/015-migrations-project-and-rental-gaps.md):
EF Core migrations, which `EfMigrations` adds after a run that changed an entity, or Marten's own
changes followed by grate's SQL files. The app only registers a `DatabaseSchemaCheck`.
`database.migrationsProject` in `model.yaml` says a solution has the project; without it, the
provider generates the older startup code (`DatabaseInitializer`, `ApplyAllDatabaseChangesOnStartup()`). Health is split by `EndpointExtensions`
into `/health` (liveness) and `/health/ready` (readiness — the DB-tagged checks).

Synthesized `GetAll` is **paged**: `CrudSynthesizer` gives it `Page`/`PageSize` params
(`QueryModel.IsPaged`), `RouteInference` keeps it on the plain collection route (page/pageSize bind
from the query string), the adapters render `Result<PagedResult<T>>` and a `PagedResult<Response>`
endpoint, and every provider's GetAll binding does `Skip`/`Take` + a total `Count`.

## Modules (bounded contexts)

`FeatureModel.Module` (plan 012) places a feature in a module. Generators never branch on it
beyond one call: `ProjectTarget.ForFeature(feature)` scopes a project target to
`Features/{Module}/{Feature}` (`Features/{Feature}` for no module, or when both have the same name), and
`RouteInference` prefixes `/api/v1/{module}`. Shared foundation code (Common, Results, persistence
abstractions, the one DbContext/store) stays on the unscoped targets. Every table uses
the database's default schema, whatever its module. `RouteInference.ControllerName` defines the
route group (one controller file per group, from `IFrameworkAdapter.GenerateControllers`).
`GenerationContext.MessagingIntegration` is set by the CLI (`Adapters/MessagingIntegration`) when
Wolverine runs on a real database; Program.cs gets Wolverine's storage options, handlers get `[NonTransactional]`, and
Marten's registration chains `IntegrateWithWolverine` (message tables in the `wolverine` schema).

## Component map

| Project | Responsibility |
|---|---|
| `ArchitectLuna.Core` | Intent Model, `ModelEditor` (ordering/duplicate rules for all model mutations), naming/route inference, validation, protected-region merge, manifest (and `ManifestPruner`), solution spec files (`Spec/`), `IFrameworkAdapter`/`IPersistenceGenerator` contracts. No knowledge of Mediator/Wolverine/EF Core/Marten/Scriban. |
| `ArchitectLuna.PackSources` | Where packs come from (plan 023): `IPackSource` per store (folder, https, git, NuGet, S3, Azure Blob Storage) in `PackSourceRegistry`, picked by the source's scheme; `PackResolver` pins, caches, checks and unpacks the same way for every store. Holds the store client libraries (NuGet.Protocol, AWSSDK.S3, Azure.Storage.Blobs, Azure.Identity) so `Core` never does. |
| `ArchitectLuna.Templates` | Scriban engine wrapper, embedded `.sbn` templates, and the `TemplateCatalog` that layers packs over them (`BuiltInPack` lists the public template ids and hooks). No knowledge of the CLI or the Intent Model's YAML shape. |
| `ArchitectLuna.Adapters.Mediator` / `ArchitectLuna.Adapters.Wolverine` | Implement `IFrameworkAdapter`; each depends only on `Core` and `Templates`, not on each other, so a third-party adapter can be added the same way without touching existing ones. |
| `ArchitectLuna.Persistence.InMemory` / `ArchitectLuna.Persistence.EfCore` / `ArchitectLuna.Persistence.Marten` | Implement `IPersistenceGenerator`; same independence property as the messaging adapters — a provider only ever adds new files, it never needs to modify another provider or adapter. InMemory is the `new api` default: zero NuGet packages, zero external process, real CRUD backed by a generated in-process store. |
| `ArchitectLuna.Ui` | Razor Pages app built directly on `Core` (no CLI dependency for model reads/writes, confirming Core's zero-console-I/O boundary is real) plus a runtime-only shell-out to the built CLI for `generate`. |
| `ArchitectLuna.Cli` | Spectre.Console.Cli entry point (`new`, `add feature/entity/crud/command/query`, `generate`, `validate`, `plan`, `apply`, `spec init/export`, `schema`, `guide`; `Output/` holds the `--json` envelope and exit codes, `Guide/` the embedded usage guide — plan 008) plus `Scaffolding/` (`SpecApplier` with `Assess` for dry runs, `SpecPlanner`, `GenerationRunner` (`Produce` renders in memory), `SolutionScaffolder` + `ProjectFiles`/`ProgramCsBuilder`/`FoundationFiles`/`InfrastructureFiles`/`TestProjectScaffolder`), which shells out to the real `dotnet` CLI for `.sln`/project creation and package references so version resolution always comes from the live NuGet feed. `AdapterRegistry`/`PersistenceRegistry` resolve `--adapter`/`--persistence` strings to concrete implementations — this is the one place that knows about every adapter and provider by name. |

## Why Scriban, and a known environment gotcha

Templates are authored in [Scriban](https://github.com/scriban/scriban), a sandboxed templating
language with no ambient file/network access — the only way a template can affect its output is
through the view model it's given. `TemplateEngine` renders with `StandardMemberRenamer`, so a
C# `CommandName` property is referenced in a template as `{{ command_name }}`.

One gotcha worth knowing if you add new `.sbn` files: MSBuild infers satellite-assembly cultures
from filenames, and a file like `Handler.cs.sbn` gets misread as culture `cs` (Czech) — the
resource silently ends up in a separate satellite assembly instead of the main one, and
`GetManifestResourceNames()` on the main assembly returns nothing at runtime. The fix, already
applied in `ArchitectLuna.Templates.csproj`, is `WithCulture="false"` on the `EmbeddedResource`
item.

## Packs and the template catalog (plan 020)

Adapters don't read embedded templates directly: they render through a `TemplateCatalog`
(`ArchitectLuna.Templates`), which resolves a template by id (`BuiltInPack.Templates`, such as
`shared/validator`) across layers: the built-in `dotnet-api` pack, then each pack the spec lists.
`hook "name"` in a built-in template inserts every pack's fill for that hook (empty without packs);
`include "id"` resolves through the same layers. Pack text renders with Scriban's strict variables and
member access; built-in text renders exactly as before, so a spec without packs gives byte-for-byte
the same files (`tests/golden/`). Templates a pack adds (`id` + `for` + `output`) are rendered by
`TemplateCatalog.RenderAddedFiles` per solution, feature, entity, command or query.

`Core/Packs/` reads `pack.yaml` (`PackLoader`), versions and ranges, the content hash, the lock
(`.architect/packs.lock`) and pack archives; it knows nothing of Scriban or HTTP.
`ArchitectLuna.PackSources` fetches packs (a folder read fresh; https, git, NuGet, S3 or Azure Blob
pinned in the lock and cached under `~/.architect-luna/packs`; plan 023), and the CLI's `Packs/`
layers them into a `PackSet`, which `SpecApplier` compares with the lock and hands to `GenerationRunner.Produce`.
`Produce` renders everything in memory, marks each `GeneratedFile` with the packs that shaped it, and
throws `TemplateRenderException` (naming pack, file, line and element) before anything is written.

## What scaffolding shells out to `dotnet` for

`new api` (and a first `apply`) calls `dotnet new sln` and one `dotnet sln add` (all projects in
one call) as real subprocesses, so the `.sln`/`.slnx` is always one MSBuild itself considers
valid. Package references are **not** added with `dotnet add package`: every package version is
pinned per target framework in `Cli/Scaffolding/TargetFrameworks.cs`, so
`ProjectFiles.WithPackageReferences` writes them straight into each `.csproj`, in exactly the
layout `dotnet add package --version` produces (one sorted ItemGroup, asset metadata on
development-dependency packages). `dotnet add package` runs a full NuGet restore per package;
with ~20 packages that was most of a scaffold's time. The solution is restored once, before
`dotnet format` (which then runs with `--no-restore`), or by the first build when formatting is
skipped. Set `ARCHITECT_LUNA_TIMINGS=1` to print each step's duration.

## Two more gotchas, found while wiring up persistence

- **A handler with a persistence-backed body must be `async`.** Both `Handler.cs.sbn` templates
  declare `Handle` as `async` unconditionally (`ValueTask<T>` for Mediator, `Task<T>` for Wolverine) (not just when persistence is configured),
  because a `HandlerBinding` body uses `await`/`SaveChangesAsync`, and a non-`async` method can't
  contain `await`. The `--persistence none` placeholder (`throw new NotImplementedException();`)
  still compiles fine inside an `async` method — it just never hits an `await`.
- **Wolverine's static `Handle` method must declare `CancellationToken cancellationToken`
  explicitly.** Unlike Mediator (whose `Handle` signature always includes one), Wolverine only supplies parameters a
  handler method actually declares — omitting it compiles for a `--persistence none` handler
  (nothing references it) and only fails once a `HandlerBinding` body starts calling
  `SaveChangesAsync(cancellationToken)`. Both `Handler.cs.sbn` templates now declare it
  unconditionally so this can't regress silently for one adapter while the other is fine.
