# Roadmap

## Done

- **M1 — `new api` skeleton scaffolding.** Shells out to real `dotnet new sln`/`sln add`/`add
  package` so the scaffolded solution always resolves live NuGet versions and has a valid
  `.sln`/`.slnx`.
- **M2 — Intent Model + `add feature`/`add command`/`add query` + `generate`.** YAML model,
  Scriban rendering, protected-region-aware file writer, manifest.
- **M2.5 — `IFrameworkAdapter` abstraction + Wolverine adapter.** Both adapters share route
  inference and the endpoint/validator templates; only message/handler shape and dispatch differ.
- **M3 — Manifest + protected regions**, verified with a real hand-edit-then-regenerate round trip.
- **M4 — Compiling end to end.** Every adapter verified by actually scaffolding, generating, and
  `dotnet build`-ing a sample solution — automated in `ArchitectLuna.EndToEnd.Tests`, not just
  eyeballed once by hand.
- **Entity-driven CRUD.** `add entity` synthesizes Create/Update/Delete + GetById/GetAll from one
  entity definition (`CrudSynthesizer`), with real REST verbs/routes (`POST`/`PUT /{id}`/`DELETE
  /{id}`/`GET /{id}`/`GET` collection) and GetById/GetAll returning actual entity data instead of
  echoing the lookup key.
- **Entities → real persistence.** `IPersistenceGenerator` is the seam (`Core/Generation/
  IPersistenceGenerator.cs`, `HandlerBinding.cs`): a messaging adapter asks the configured provider
  for a handler's body plus one injected dependency. Three providers exist — `efcore-postgres` and
  `efcore-sqlserver` (`ArchitectLuna.Persistence.EfCore`, one implementation parameterized by
  provider kind: domain entity class + `IEntityTypeConfiguration<T>` per entity, one `DbContext`
  with a `DbSet<T>` per entity) and `marten` (`ArchitectLuna.Persistence.Marten`: a plain document
  class per entity, `IDocumentSession` Store/Load/Delete/Query, no DbContext-equivalent needed).
  Verified for every adapter × persistence combination.
- **CI pipeline.** `.github/workflows/ci.yml`: build+test on every push/PR (no branch filter), plus
  a smoke-test matrix that scaffolds, generates, and builds a real solution for every
  adapter × persistence combination.
- **A UI layer directly over `ArchitectLuna.Core`.** `ArchitectLuna.Ui` (Razor Pages): read-only
  model viewer, an add-entity form using Core directly (no CLI shell-out for model edits), and a
  generate button that shells out to the built CLI. Confirms Core's zero-console-I/O boundary is
  real, not aspirational — the UI never needed to touch `ArchitectLuna.Cli`'s own code.
- **Package `architect-luna` as a real `dotnet tool`.** `ArchitectLuna.Cli.csproj` has
  `PackAsTool`/`ToolCommandName`/`PackageId`/`Version`/`PackageReadmeFile` set; `dotnet pack` +
  `dotnet tool install --global --add-source ./nupkg architect-luna` verified end to end — bare
  `architect-luna` command, run from an arbitrary directory, scaffolds and generates a real
  buildable solution. See README's "Installing" section. Publishing to a real feed is now
  automated — see the "Automated publish to a real feed" entry below.
- **A zero-setup `in-memory` persistence provider, made the `new api` default.**
  `ArchitectLuna.Persistence.InMemory` (`InMemoryPersistenceGenerator`) implements
  `IPersistenceGenerator` exactly like EF Core/Marten, but needs no NuGet package and no external
  process: one generated `InMemoryStore` (a `ConcurrentDictionary` keyed by entity type + id,
  registered as a DI singleton) backs every entity's Create/Update/Delete/GetById/GetAll. This
  closes the gap where a freshly scaffolded solution's handlers all threw
  `NotImplementedException` unless you separately stood up Postgres/SQL Server — now `new api`
  with no flags produces a solution that builds *and* serves real CRUD immediately (verified by
  running the generated API and curling Create/GetById/GetAll/Update/Delete against it, not just
  `dotnet build`). `--persistence none` still exists as an explicit opt-out for
  placeholder-only handlers. Covered by `ArchitectLuna.EndToEnd.Tests` and the CI smoke matrix
  for both adapters; that same pass also added the previously-missing `marten` cases to
  `GeneratedSolutionBuildTests` (it was in the CI smoke matrix but absent from the xUnit suite).
- **Clean Architecture layering as an alternative to vertical slice.** `--architecture
  clean-architecture` (default remains `vertical-slice`) splits generated code across four real
  projects — Domain/Application/Infrastructure/Api — sharing the same Intent Model, adapters, and
  persistence providers as vertical slice. `GenerationContext` carries four independent
  `ProjectTarget`s so adapters/persistence generators never branch on layout (see
  `docs/ARCHITECTURE.md`'s "Layout" section); EF Core's persistence generator emits an
  `I{Solution}DbContext` interface in Application (implemented by the concrete `DbContext` in
  Infrastructure) so the dependency rule — Application never references Infrastructure — actually
  holds, not just by convention. Verified end to end for every adapter × persistence combination in
  both layouts (`CleanArchitectureBuildTests`), including that a fresh scaffold compiles *before*
  the first `generate` run.
- **Production-readiness baseline, every scaffold.** Swagger (`Swashbuckle.AspNetCore`), health
  checks at `/health`, a global `ExceptionHandlingMiddleware` (maps `KeyNotFoundException` → 404,
  anything else → 500 as a `problem+json` body), Serilog console logging, and an xUnit test project
  (`{Solution}.Api.Tests`, plus `{Solution}.Application.Tests` for Clean Architecture) are part of
  every `new api` scaffold now, not a follow-up step.
- **Docker, every scaffold.** A multi-stage `Dockerfile` (restores/publishes the whole solution,
  runs just the Api project) and a `docker-compose.yml` — with a `db` service (Postgres or SQL
  Server, matching `--persistence`) wired via `ConnectionStrings__Default` when persistence is
  configured — plus `Properties/launchSettings.json` and an `appsettings.json`/
  `appsettings.Development.json` split (base file has no secrets; the dev connection string lives
  only in the gitignorable Development file).
- **Automated publish to a real feed.** `.github/workflows/publish-nuget.yml` packs
  `architect-luna` and pushes it to the team's Azure Artifacts feed (`Nuget-Packages`,
  `LoadshednomoConsulting` org) on every push to `master`, with auto-generated versions
  (`<VERSION_PREFIX>.<run number>`, patch = workflow run number) and a build + fast-test gate.
  Needs a one-time `AZURE_ARTIFACTS_PAT` repo secret (Azure DevOps PAT, Packaging Read & Write) —
  setup documented at the top of the workflow file; consumer install documented in README's
  "Installing" section.

- **Production foundation + three-tier testing layer** (plan:
  `docs/plans/001-production-foundation-and-testing-layer.md`; requirements:
  `docs/requirements/001-implementation-architecture.md` + `002-testing-layer.md`). Every scaffold
  now ships the Result pattern (`Result`/`Result<T>`/`Error`/`ValidationError`/`PagedResult<T>` —
  handlers return results, endpoints map them to 201/200/204 + 400/404/409/401/403/500 via one
  `ToProblem()` extension), `BaseEntity` (replaced by behaviour interfaces in plan 013),
  `IUserContext`/`IDateTimeProvider` abstractions with HTTP/system implementations, correlation-ID
  + exception middleware, Serilog request logging, and a Request/Response DTO + extension-method
  mapping layer per slice. Startup is the clean extension shape (`UseApiLogging`, `AddApi`/
  `AddApplication`/`AddInfrastructure`, `UseApiMiddleware`, `MapApiEndpoints`) built by
  `FoundationFiles`/`ProgramCsBuilder`; `IPersistenceGenerator` registration moved from Program.cs
  splicing to the generated `AddInfrastructure`. Clean Architecture gained a fifth `Contracts`
  project (and became the `new api` default per the requirement doc); ordering rules moved to
  `Core/Editing/ModelEditor` with a new `add crud` verb. Testing is now three tiers: categorized
  `Core.Tests`, an in-memory `Template.Tests` snapshot project (foundation presence, Program.cs
  shape, slice file sets, layer-leak checks — milliseconds, no I/O), and an expanded E2E suite
  (ordering error paths through the real CLI, widened clean-architecture matrix, and a `dotnet
  test` run of a generated solution's own test suite — which immediately caught that core
  WolverineFx stopped shipping its runtime compiler: generated Wolverine apps compiled but threw
  at startup; fixed via `WolverineFx.RuntimeCompilation` + `opts.UseRuntimeCompilation()`).
- **Pagination for generated GetAll queries** (plan: `docs/plans/002-crud-getall-pagination.md`).
  Every CRUD-synthesized `GetAll{Entity}` query now accepts `page`/`pageSize` query-string
  parameters and returns `Result<PagedResult<T>>` — `PagedResult<T>` existed since the production
  foundation but was unused dead code until now. All three persistence providers page with
  `Skip`/`Take` (or the Marten/EF Core equivalent) instead of loading the entire table, ordered by
  `Id` for deterministic paging; missing `page` defaults to 1, missing/oversized `pageSize`
  defaults to and caps at 20/100 respectively (a resource-exhaustion guard added while merging
  with plan 003 below). Works identically across `mediatr`/`wolverine` and both
  `vertical-slice`/`clean-architecture` layouts — Page/PageSize never join `QueryModel.Params`, so
  the route stays the plain collection route (`GET /api/{feature}`) with no `RouteInference`
  changes. Out of scope: hand-authored `add query --collection` queries (not CRUD-synthesized) are
  still unbounded; a typed Contracts `PagedResponse<T>` DTO (currently an anonymous object) is a
  follow-up. *(Closed — see the standard response envelope entry below: `GetAll` now returns a
  typed `PagedResponse<T>`.)*
- **Runnable persistence + schema init + production hardening** (plan:
  `docs/plans/003-runnable-persistence-and-schema-init.md`, developed in parallel with plan 002
  above and merged alongside it). Generated `efcore-postgres`/`efcore-sqlserver`/`marten`
  solutions now create their own schema at startup and serve real CRUD against a live database
  with no manual migration step — verified end to end against a live Postgres for MediatR+EF Core,
  Wolverine+Marten, and Wolverine+EF Core, not just `dotnet build`. Each provider emits an
  `AddPersistence` extension (regenerated per `generate` with full entity knowledge, replacing the
  old scaffold-time `BuildServiceRegistration`): EF Core adds a `DatabaseInitializer`
  (migrate-else-`EnsureCreated`) + `DatabaseHealthCheck` + connection resilience; Marten registers
  every document type + `ApplyAllDatabaseChangesOnStartup()` + a health check. `/health` (liveness)
  and `/health/ready` (DB readiness) are split. Wolverine handlers set
  `ServiceLocationPolicy.AlwaysAllowed` so they resolve the injected
  `DbContext`/`IDocumentSession` (Wolverine 6 otherwise throws at the first message). EF Core's
  `Design` package is deliberately not scaffolded (its `PrivateAssets=all` split the `Relational`
  assembly version between compile and runtime and threw at startup); migrations are a documented
  opt-in.
- **Standard `ApiResponse<T>` response envelope + Controller output** (plan:
  `docs/plans/004-standard-response-envelope-and-controllers.md`, requirements:
  `docs/requirements/004-standards-return-types.md`). Every generated API response is now wrapped
  in `{ success, payload, error }` regardless of adapter (MediatR/Wolverine), persistence provider
  (EF Core/Marten/in-memory/none), or `--api-style`. Centralized
  `src/{Solution}.Api/Results/ResultExtensions.cs` (`ToOkResponse`/`ToCreatedResponse`/
  `ToNoContentResponse`/`ToErrorResponse`/`ToValidationErrorResponse`) replaces per-endpoint
  `Results.Ok`/`Results.Created`/`Results.Problem`/`Results.ValidationProblem` calls; OpenAPI
  metadata documents `ApiResponse<T>`, not the raw response DTO. `GetAll` returns a typed
  `PagedResponse<T>` (`src/{Solution}.Contracts/Common/PagedResponse.cs`) instead of an anonymous
  paging object. New `--api-style controllers` (default remains `minimal-api`) generates
  `[ApiController]` actions instead of `IEndpointDefinition` Minimal API classes, via a parallel
  `ResultActionExtensions` (`IActionResult`-returning) sharing the same envelope/status-code
  mapping — the two styles are contractually identical over HTTP. `ArchitectLuna.Ui` has no
  API-style picker yet (gap).

- **Generation quality, entity sync, and database readiness** (plan:
  `docs/plans/005-generation-quality-and-db-readiness.md`; requirements:
  `docs/requirements/003-improvements.md`). `add field`/`update entity --add-field` add a field to
  an existing entity and resync every dependent artifact (persistence config, commands, queries,
  validators, mappings, handlers) through the same pipeline `generate` uses; `sync entity` and
  `config set database.applyMode` round out the CLI surface. Field-type-based default validation
  (`NotEmpty`/`GreaterThan(0)`/`EmailAddress`/etc.) now layers under explicit `--rule` entries
  instead of validators being 100% explicit-rule-only. Generated output is auto-formatted with
  `dotnet format` after `generate`/`new api` (`--no-format` to skip). The exception middleware maps
  `DbUpdateConcurrencyException` to 409 and `DbUpdateException` to a logged 500. EF Core solutions
  ship `Microsoft.EntityFrameworkCore.Design` and a design-time `DbContext` factory, so `dotnet ef
  migrations add`/`database update` work out of the box (closing the formerly-tracked "EF Core
  migrations" near-term item). A new `database.applyMode` (`manual`/`on-generate`/`on-startup`) setting drives EF Core
  startup migration/`on-generate` `dotnet ef database update` and Marten's
  `AutoCreateSchemaObjects`. Docker/Compose gained health checks. The separate `Contracts` project
  is gone — Request/Response DTOs now live in a `Contracts/` subfolder of each Application feature
  slice in both layouts. `add entity`/`add crud` offer to create a missing feature
  (`--yes`/`--create-missing` for non-interactive use) instead of just failing. The generated
  README documents all of the above. Verified via the Core/Template snapshot tiers (198 tests);
  the full E2E adapter × persistence × layout matrix needs to be re-run/confirmed in CI — this
  session's sandbox network made `dotnet add package`-heavy E2E runs impractically slow to
  complete locally (see the plan's Outcome section).

- **Scaffold reliability, .sln/.slnx support, and route uniqueness** (plan:
  `docs/plans/006-scaffold-reliability-and-route-uniqueness.md`). Every scaffolded package is
  pinned per target framework (`TargetFrameworks` catalog; `new api --framework net10.0|net11.0`,
  .NET 10 the default and floor) — an unpinned "latest" Microsoft.AspNetCore.Mvc.Testing 11.x had
  made `new api` fail on .NET 10. `--solution-format slnx|sln`; `dotnet format` and the generated
  Dockerfile find whichever solution file exists (formatting had silently never run on `.slnx`).
  Later entities in a feature nest their routes (`/api/invoices/line-items`), bespoke operations in
  entity features carry their name, and remaining route clashes are `generate`-time validation
  errors (two entities in one feature used to crash at runtime). Hand-edited protected regions
  whose generator output changed are reported as warnings, and region hashes ignore whitespace.
  Paged list queries now default `page`/`pageSize` to 1/20 in the generated query record, so
  `GET /api/{feature}` with no paging parameters works (it returned 500 before).

- **One spec file in, whole solution out** (plan: `docs/plans/007-spec-file-apply.md`; BMAD
  Epic 1 / Sprint 1 in `_bmad-output/`). `architect-luna apply <spec>` scaffolds, models and
  generates a whole solution from one YAML spec (scaffold options, features, entities, fields,
  rules, bespoke commands/queries) and brings it up to date when the spec changes: hand-edited
  regions kept, scaffold-fixed settings refused, removals only with `--allow-removals` (hand-edited
  files backed up to `.architect/removed/`). `spec export` writes a spec from an existing model.
  Samples in `samples/`; proven by `SpecApplyTests`.
- **Mediator replaces MediatR** (Sprint 1, Story 1.7). MediatR 13+ needs a paid licence for
  commercial use that every generated client project would inherit; the default adapter is now
  `mediator` (martinothamar/Mediator, MIT, source-generated, `ValueTask` handlers, registered
  Scoped). The old `mediatr` value stops with migration guidance in `new api`, `apply` and
  `generate` instead of half-converting a project.
- **AI-native CLI** (plan: `docs/plans/008-ai-native-cli.md`; BMAD Epic 2 / Sprint 2 track A).
  One surface for people and agents: `validate` (line/column/path, stable error codes,
  did-you-mean), `plan` / `apply --dry-run` (changes, endpoints, files; writes nothing), `--json`
  on validate/plan/apply with stable exit codes (0/1/2/3/64), a JSON Schema for spec files
  (`schema/`, `architect-luna schema`) generated from the loader's own definition, `spec init`,
  `guide` (usage guide shipped in the tool), `--help` examples everywhere, `AGENTS.md`/`CLAUDE.md`
  in every new solution, and the `architect-luna` Claude skill (description → spec → solution).
- **MCP server** (plan: `docs/plans/009-mcp-server.md`; docs: `docs/mcp.md`). `architect-luna-mcp`
  serves the spec workflow over the Model Context Protocol (stdio and streamable HTTP) with the
  official C# SDK, in-process on the CLI's own services: `init_spec`, `write_spec`,
  `validate_spec`, `plan`, `apply`, `export_spec`, `build_solution`, the guide, schema and samples.
  Writes are guarded to the server's workspace folders.

- **.NET Aspire AppHost + solution README** (plan 011). Every generated solution gets
  `src/<Solution>.AppHost` (starts the database its persistence option needs, the API and the Aspire
  dashboard), and a root README with the projects and how to run
  them.

- **Modules, split specs/models, grouped controllers, Wolverine at the database level** (plan:
  `docs/plans/012-modules-split-specs-wolverine-db.md`). Features can belong to a module (bounded
  context): code under `Features/{Module}/{Feature}/`, routes under `/api/{module}/`. Specs `include:` files/folders (one feature per file) and
  `.architect/model.yaml` is split into one file per feature. `apiStyle: controllers` generates one
  controller per route group. Wolverine + EF Core/Marten uses Wolverine's
  durable storage. Controllers use `[Route("api/.../[controller]")]`
  (kebab-case token transformer) with relative action routes and a constructor-injected dispatcher.
  Every scaffold has `/health/live|ready|startup` probes and a non-root image. Samples `samples/commerce` and `samples/clinic`.

- **DbContext factories, entity behaviours, always-formatted output** (plan:
  `docs/plans/013-db-factory-entity-interfaces-formatting.md`). Handlers open short-lived contexts that
  carry the request context; entities implement `IAudit`/`ICorrelation`/`ISoftDelete` per the spec's
  `behaviours`; the only connection string in the app is the development one; output is linted by `dotnet format`.

- **Engine gaps from a real solution (plan 014).** Bespoke handlers get their storage and a `services`
  region; queries say what they return (`returns`, `collection`, `paged`); `readOnly` fields and
  `references` between entities; required dates are validated; each solution has its own local ports;
  the health test skips without a database; `handlersToWrite` lists only what is left; commands without
  fields take no body; routes are versioned (`/api/v1`, `apiVersion`).
- **Migrations project and the gaps of a rental service (plan 015).** New solutions have a runnable
  `{Solution}.Migrations` project, the only thing that changes the schema: EF Core migrations, added by `apply`
  when an entity changes, or Marten's changes and SQL files run by grate. Commands declare `returns` and
  `kind: action`; fields can be an `enum`, `unique` or have a `default`; query parameters take `rules`;
  a broken database constraint answers 409; `apply` backs up edits outside regions; unknown types and rules
  give a warning; the CLI and the MCP server share one version.

- **Evolving a solution safely (plan 017).** Entity results carry generated `From`/`Projection`, so
  hand-written handlers survive field changes; a migration that couldn't be added is retried; `renamedFrom`
  renames a column with its data; `index: true`; warnings for rows a schema change fills; number rules on
  small types; `spec init --framework`; clean .NET 11 builds. Proven by `samples/auto-workshop`.

- **Entity renames and column sizes (plan 017, gaps 13 and 14; Sprint 4 track B).** `renamedFrom` on an entity
  renames its table with its rows, keys and indexes (EF Core) and moves hand-written regions to the renamed
  files; `MaximumLength(n)` sizes a string's column (`varchar(n)`/`nvarchar(n)`), with a `column-shortened`
  warning when a limit gets smaller.

- **Packs foundation (plan 020, Sprint 5 track D).** Teams change what is generated without forking:
  a pack (`pack.yaml` + Scriban templates, nothing that runs) replaces built-in templates by id, fills
  hooks inside them and adds files per solution, feature, entity, command or query. Packs come from a
  local folder (read fresh every `apply`, the prototype loop) or an https zip (downloaded once, cached,
  pinned by SHA-256); `.architect/packs.lock` pins them, `apply`/`plan` report which pack changed and the
  files it shapes, `--locked` guards CI, `packs list|update|pack`, MCP `list_packs`/`update_packs`. A
  failing template writes nothing (13.1). A golden corpus pins every generated byte of three samples in
  40 combinations (14.1). Guide: `docs/packs.md`; example: `packs/examples/house-rules`.

- **Packs from any store (plan 023, stories 14.14 and 14.18).** One pluggable source layer
  (`ArchitectLuna.PackSources`): a pack's `source` picks the store by its scheme: a folder, https,
  git (`git+https://`, `git+ssh://`, with `ref` and `path`), a NuGet feed (`nuget:<id>`, `version`,
  `feed`), Amazon S3 (`s3://`) or Azure Blob Storage (`azblob://`). Every remote pack is pinned in the
  lock (commit, package version, SHA-256) and cached, so builds repeat and work offline; `packs update`
  moves the pins. Private stores sign in from the environment only (git credentials, nuget.config or a
  credential provider, AWS and Azure default credentials, `ARCHITECT_LUNA_PACK_TOKEN_<HOST>`).
  `packs pack --format nupkg` makes a NuGet package. A new store is one `IPackSource` class.

- **Pattern packs and the life of a pack (plan 024, stories 14.10, 14.11, 14.19).** A pack adds its own
  spec keys (`luna-saga/sagas:` on a feature, `luna-chain/chain:` on a command), checked by `validate`
  against the pack's JSON Schema with the spec's line, and generates files per use; it can inject
  services into handlers (`handler.services`), register services (`PackRegistrations.cs`) and add NuGet
  packages. `packs check` builds and tests a pack and enforces version rules against the published
  version. Seven example packs, each proven against a running service: luna-chain, luna-saga,
  luna-messaging (outbox + inbox), luna-auth, luna-resilience, luna-audit, luna-mapster.

## Near-term — get to a demoable prototype

- **Left from plan 017 (AutoWorkshop).** Filter an entity's list by a link (`GET /vehicles?customerId=`,
  story 9.3) so "X's Ys" needs no hand-written query; a generated smoke test that doesn't wait ~60 s on a
  missing database.

- **Language-neutral Core (before the first non-C# language).** Core still carries C# in its
  vocabulary: field types are C# names (`Guid`, `long`, `DateTime?`, CRUD's `Id: Guid`), rules are
  FluentValidation expressions, `HandlerBinding.Body` is C# source, `ApiStyle`/`PersistenceProvider`
  enums and `ModelValidator`'s adapter list name .NET frameworks, `GenerationContext` speaks
  namespaces/projects, protected regions use `//` comments, and all scaffolding lives in the
  .NET-only CLI. Needs: a neutral type and rule vocabulary (mapped per language), a language-pack
  seam that owns adapters + persistence + scaffolding + type map + comment syntax, and moving the
  framework enums out of Core. Broken into stories: BMAD **Epic 3** (`_bmad-output/planning-artifacts/epics.md`,
  stories 3.1–3.10, backlog); implementation scheduled separately.
- **Modules follow-ups (plan 012).** `--module` on `add feature` and in the UI; `spec export`
  into one file per feature; projects-per-module and DbContext-per-module options.

- **Re-enable automatic CI and publishing.** Both workflows were switched to manual-only
  (`workflow_dispatch`) on 2026-12-22 as premature until whole-project generation works; restore
  the triggers noted at the top of each workflow file.

- **CI cell for .NET 11.** `--framework net11.0` pins are in place but unverified by a build;
  add a .NET 11 SDK smoke cell.

- **MCP server for the CLI.** With `--json` and stable exit codes (plan 008) an MCP wrapper is
  thin: tools for validate/plan/apply/schema so any MCP client can drive ArchitectLuna directly.
- **`invero doctor` / `--verify`.** Run `dotnet build` after `generate` and map errors back to the
  offending `model.yaml` entry, so a bad field type or a naming collision surfaces immediately
  instead of at the next manual build.
- **`adapter switch`.** Regenerate an existing model onto a different adapter in place — the
  proof that `IFrameworkAdapter` is a real seam, not just a naming convention.
- **Grouped/split operation-layout mode** (docs/requirements/003-improvements.md §3.3). Command +
  handler + result in one file is now the (already-shipped) default; the `split` alternative that
  breaks them into separate files was descoped from plan 005.
- **UI: `--rule` support in the add-entity form.** The CLI's `add entity --rule Field:RuleExpr`
  has no UI equivalent yet (self-disclosed gap from the UI build) — only Name/Type field rows.
- **UI: `add field`, `config set`, and compound-command support.** New in plan 005; the UI's
  add-entity form doesn't yet cover any of it.

- **Spec follow-ups (from plan 007).** Spec support in `ArchitectLuna.Ui` (it could use the JSON
  Schema from plan 008); identity-preserving renames of features, commands and queries (fields
  and entities have `renamedFrom`; anything else renamed is a removal plus an addition).
- **Automatic MediatR → Mediator migration for existing projects.** Today `generate` stops with
  step-by-step guidance; an automated move fits the `adapter switch` item.
- **YamlDotNet 16.2.0 has a known high-severity advisory** (GHSA-r5w3-c3gf-w53h, NuGet warning
  NU1903). Bump it in `ArchitectLuna.Core` and re-run the YAML round-trip tests.

## Medium-term

- **`SchemaVersion` migration.** `ArchitectModel.SchemaVersion` exists but nothing reads it yet;
  once the YAML shape needs to change, this is what upgrades an older `model.yaml` in place.

## Longer-term

- **Reusable modules and more languages.** Import a team's own modules from a core repo by version, and
  generate them in any language a pack exists for. How it will work, the order of work and the open
  decisions: [plan 016](plans/016-reusable-modules-and-languages.md). The language half is the
  "Language-neutral Core" item above (Epic 3); modules are Epic 5.
- **Versions and upgrades.** Record the Luna version in each solution, rules for version numbers, and an
  `upgrade` command that also changes files written once: Epic 7 in `_bmad-output/planning-artifacts/epics.md`.
- **Markers for generated code.** A header on every generated file, tracing a file to its spec, and a check
  for pipelines: Epic 6 in `_bmad-output/planning-artifacts/epics.md`.
- **FastEndpoints adapter**, then a non-.NET adapter (NestJS or Spring) as the real test of
  whether `IFrameworkAdapter`'s language-agnostic parts of the design (route inference, CRUD
  synthesis) hold up outside .NET.
