# ArchitectLuna

ArchitectLuna is a CLI code generator for .NET APIs — think "Intent Architect Lite." A small
YAML **Intent Model** (`.architect/model.yaml`) describes a solution's features and entities;
`architect-luna generate` turns that into a working API: commands, handlers, validators, and
minimal-API endpoints — with real persistence wired in if you ask for it.

**New here?** Start with the [user guide](docs/guide/README.md) and the
[sample gallery](samples/README.md): a ten-minute getting-started, the full spec reference, a
cookbook, and twenty sample specs.

It supports two interchangeable backend adapters — **Mediator** and **Wolverine** — that produce
different implementations from the *same* model, four interchangeable persistence providers —
**In-Memory**, **EF Core / Postgres**, **EF Core / SQL Server**, and **Marten** — that plug real
CRUD into generated handlers, and two interchangeable solution layouts — **Clean Architecture**
(the default: Api/Application/Domain/Infrastructure as four real projects, dependency rule pointing
inward — Request/Response DTOs live in a `Contracts/` subfolder of each Application feature slice,
not a separate project) and **vertical slice** (one Api project, features live inside it). Switching
`--adapter`
changes how a request is dispatched (Mediator's `ISender` vs Wolverine's `IMessageBus`); switching
`--persistence` changes how a handler talks to storage; switching `--architecture` changes which
projects the generated files land in. None of the three ever changes the route shape or HTTP
surface, because every adapter renders endpoints from the same shared templates regardless of
where they end up on disk.

**Handlers ship with real, working CRUD logic by default** — `--persistence in-memory` (the
default for `new api`) needs no database, no connection string, and no extra NuGet package: a
freshly scaffolded solution builds and runs immediately, and every generated endpoint does real
Create/Read/Update/Delete against a process-lifetime store instead of throwing
`NotImplementedException`. Swap in `efcore-postgres`, `efcore-sqlserver`, or `marten` when you need
data to survive a restart — same generated shapes, same handler call sites, just a different
storage backend wired in.

Every scaffolded solution — either layout — compiles and runs immediately with the full
**production foundation**: a Result pattern (`Result`/`Result<T>`/`Error`/`ValidationError`/
`PagedResult<T>`) that handlers return and endpoints translate to consistent HTTP status codes, a
interfaces for common entity behaviour (`IEntity`, `IAudit`, `ICorrelation`, `ISoftDelete`), `IUserContext` + `IDateTimeProvider` abstractions
(HTTP-backed implementations provided), correlation-ID + exception-handling middleware, Serilog
request logging, Swagger, health checks (`/health`), a mapping layer (Request/Response DTOs with
explicit extension-method mappings), a **.NET Aspire AppHost** (`src/<Solution>.AppHost`: one
`dotnet run` starts the API, the database its persistence option needs and the Aspire dashboard,
with the connection string handed over by Aspire), OpenTelemetry logs, traces and metrics
(`builder.AddApiTelemetry()`, an extension method in the API itself),
a root `README.md` that gives a one-screen overview of the projects and how to run them,
a Dockerfile + docker-compose.yml,
`launchSettings.json`/`appsettings.json` split by environment, generated docs and `.editorconfig`,
and xUnit test projects already wired up. Startup stays clean — `Program.cs` is just
`UseApiLogging` + `AddApi`/`AddApplication`/`AddInfrastructure` + `UseApiMiddleware`/`MapApiEndpoints`;
every registration detail lives behind those generated extension methods, and adding a feature
never edits `Program.cs`. There's nothing to bolt on by hand before the first `generate` run.

## At a glance

| Project | What it is | Run it |
| --- | --- | --- |
| `src/ArchitectLuna.Cli` | The `architect-luna` CLI: spec file in, whole .NET API solution out | `dotnet run --project src/ArchitectLuna.Cli -- apply samples/billing/solution.yaml --output ./out` |
| `src/ArchitectLuna.Mcp` | The `architect-luna-mcp` MCP server: the same tool for AI agents (Claude Code, Claude Desktop, any MCP client) | `claude mcp add architect-luna -- architect-luna-mcp` (see [docs/mcp.md](docs/mcp.md)) |
| `src/ArchitectLuna.Ui` | Razor Pages viewer/editor for a solution's model | `dotnet run --project src/ArchitectLuna.Ui` |
| `src/ArchitectLuna.Core`, `.Templates`, `.Adapters.*`, `.Persistence.*` | The generator's libraries (model, templates, Mediator/Wolverine, in-memory/EF Core/Marten) | used by the three above |
| `tests/*` | Fast suites (Core, Template, Mcp) and the slow end-to-end suite | `dotnet test tests/ArchitectLuna.Core.Tests` (see [Repo layout](#repo-layout)) |

Needs the .NET 10 SDK. Build everything with `dotnet build ArchitectLuna.slnx`. Then: write a spec
(`architect-luna spec init`), `architect-luna validate`, `architect-luna plan`, `architect-luna
apply`, and `dotnet build` / `dotnet run` the generated solution. [One spec, whole
solution](#one-spec-whole-solution-apply) walks through it; [Using it from an AI
agent](#using-it-from-an-ai-agent-mcp) connects the MCP server.

## The core idea: entity outwards

An **entity** is the source of truth for a feature's domain data. Everything downstream —
commands, queries, handlers, validators, endpoints, and (if persistence is configured) the actual
storage class — is generated *outward* from the entity, not hand-authored independently of it:

```
entity ──▶ commands (Create/Update/Delete) ──▶ handlers (real CRUD, unless --persistence none) ──▶ validators ──▶ endpoints
       └─▶ queries (GetById/GetAll)        ──▶ handlers (real reads,  unless --persistence none)                └─▶ endpoints
```

One `add entity` call gives you a full Create/Read/Update/Delete/List slice. You can still hand-add
bespoke commands/queries beyond CRUD with `add command` / `add query` when you need something an
entity's standard shape doesn't cover.

## Installing

`ArchitectLuna.Cli.csproj` is already set up as a [.NET tool](https://learn.microsoft.com/dotnet/core/tools/global-tools)
(`PackAsTool`, `ToolCommandName` = `architect-luna`, `PackageId` = `architect-luna`). Packaging it
and installing it globally makes `architect-luna` a normal command on your `PATH`, runnable from
**any** project folder — not just this repo.

### 0. Install from the team feed (no checkout needed)

Every merge to `master` automatically publishes the tool to the team's Azure Artifacts feed (see
"Publishing" below), so the fastest path is to install straight from there:

```bash
dotnet tool install --global architect-luna \
  --add-source https://pkgs.dev.azure.com/LoadshednomoConsulting/_packaging/Nuget-Packages/nuget/v3/index.json
```

The feed is private, so your machine needs Azure Artifacts credentials — either the
[Azure Artifacts Credential Provider](https://github.com/microsoft/artifacts-credprovider) (it
prompts for a device login on first restore) or a `nuget.config` entry with a PAT. Registering the
feed once makes updates a one-liner:

```xml
<add key="Nuget-Packages" value="https://pkgs.dev.azure.com/LoadshednomoConsulting/_packaging/Nuget-Packages/nuget/v3/index.json" />
```

```bash
dotnet tool update --global architect-luna
dotnet tool update --global architect-luna-mcp   # the MCP server, if you use it
```

**Update both together.** The CLI and the MCP server are published as one version, and `--version` on each
prints it. If the two differ, the docs and an agent's MCP tools describe commands the other doesn't have.

The steps below are the local, feed-free path — useful offline or when testing unmerged changes.

### 1. Package it as a NuGet tool (`dotnet pack`)

```bash
# From the repo root
dotnet pack src/ArchitectLuna.Cli -c Release -o ./nupkg
dotnet pack src/ArchitectLuna.Mcp -c Release -o ./nupkg
```

This produces `./nupkg/architect-luna.<version>.nupkg` and `architect-luna-mcp.<version>.nupkg`,
self-contained .NET tool packages (both take their version from `<Version>` in
`src/Directory.Build.props`). Nothing here
needs network access beyond restoring the CLI's own build-time dependencies (Spectre.Console.Cli);
no separate publish step is required to produce the package.

### 2. Install it globally

**From the local folder you just packed** — no NuGet feed involved, works entirely offline once
`dotnet pack` has run:

```bash
dotnet tool install --global --add-source ./nupkg architect-luna
dotnet tool install --global --add-source ./nupkg architect-luna-mcp
```

**From a published feed** — the team feed (step 0 above) is published automatically on every merge
to `master` (see step 4), so this is rarely needed by hand:

```bash
dotnet tool install --global architect-luna --add-source <your-feed-url>
# or, if the feed is already registered via `dotnet nuget add source` / nuget.config:
dotnet tool install --global architect-luna
```

Either way, `dotnet tool install --global` puts the command on `~/.dotnet/tools`, which needs to be
on your shell's `PATH` (the installer prints the one-liner to add it if it isn't already — usually
`export PATH="$PATH:$HOME/.dotnet/tools"` in your shell profile).

### 3. Run it on any project folder

Once installed, `architect-luna` behaves like any other global CLI — no relative paths, no `dotnet
run --project ...`, no reference to this repo's checkout at all:

```bash
cd ~/anywhere/you/want/a/new/api        # or an existing folder for `add feature`/`add entity`/`generate`
architect-luna new api MyApp
cd MyApp
architect-luna add feature Orders
architect-luna add entity Orders Order --field CustomerId:Guid --field Total:decimal
architect-luna generate
dotnet build && dotnet run --project src/MyApp.Api
```

`new api` defaults to `--persistence in-memory`, so the `dotnet run` above serves a fully working
CRUD API immediately — no database to stand up first (see "The core idea" above).

### 4. Publishing — automatic on every merge to `master`

> **Paused (2026-12-22):** both GitHub Actions workflows (`ci.yml` and `publish-nuget.yml`) are
> currently manual-only (`workflow_dispatch`) until the tool does end-to-end project generation.
> Run them from the repo's Actions tab with "Run workflow". To restore automatic runs, put back the
> `push`/`pull_request` triggers noted in the comment at the top of each workflow file.

`.github/workflows/publish-nuget.yml` packs the CLI and the MCP server and pushes both to the Azure Artifacts feed
(`Nuget-Packages` in the `LoadshednomoConsulting` org) on every push to `master`. Nobody runs
`dotnet nuget push` by hand:

- **Versioning is automatic**: each publish is `<major.minor>.<run number>` (e.g. `0.2.42`) —
  the workflow's run number is the build number, so versions increase monotonically and
  `dotnet tool update` always sees new merges as newer. Bump major/minor by editing
  `<Version>` in `src/Directory.Build.props`; local `dotnet pack` runs use that version as it is.
- **Gated**: the publish job builds the solution and runs the fast test suite first (the full
  E2E matrix runs on the same push via `ci.yml`), and pushes with `--skip-duplicate` so re-runs
  are harmless.
- **One-time setup**: the repo needs an `AZURE_ARTIFACTS_PAT` Actions secret — an Azure DevOps PAT
  with *Packaging → Read & write* scope. Details in the comment at the top of the workflow file.

### Updating / uninstalling

- **Pick up code changes after pulling a newer version of this repo:**
  re-run both `dotnet pack` commands, then
  `dotnet tool update --global --add-source ./nupkg architect-luna` and the same for `architect-luna-mcp`
  (bump `<Version>` in `src/Directory.Build.props` first if you want `dotnet tool update` to see it
  as newer — otherwise `dotnet tool uninstall --global architect-luna` then re-install is the
  reliable path for a same-version rebuild).
- **From a published feed:** `dotnet tool update --global architect-luna` and
  `dotnet tool update --global architect-luna-mcp`, always both.
- **Uninstall entirely:** `dotnet tool uninstall --global architect-luna`.
- **Check what's installed and where:** `dotnet tool list --global`; `architect-luna --version` and
  `architect-luna-mcp --version` should print the same.

## Quick start

```bash
# Scaffold a new API solution (creates the .sln, an ASP.NET Core minimal-API project,
# Docker/Swagger/health-checks/logging, a test project, and .architect/model.yaml).
# No flags needed for a working, database-free API:
architect-luna new api BillingService
cd BillingService

# Group related entities/commands/queries under a feature
architect-luna add feature Invoices

# One entity call synthesizes Create/Update/Delete + GetById/GetAll
architect-luna add entity Invoices Invoice \
  --field CustomerId:Guid \
  --field AmountCents:long \
  --field Currency:string \
  --rule "AmountCents:GreaterThan(0)" \
  --rule "Currency:MaximumLength(3)"

# Render the model to real C# files — handlers get real Save/Find/Remove CRUD against the
# generated in-memory store, not a placeholder throw
architect-luna generate

dotnet build
dotnet run --project src/BillingService.Api   # POST/GET/PUT/DELETE /api/v1/invoices work immediately
```

`--adapter` is `mediator` or `wolverine` (default `mediator`). `mediator` is the MIT-licensed
[Mediator](https://github.com/martinothamar/Mediator) library (source-generated, `ISender`,
`IRequestHandler` returning `ValueTask`); it replaced MediatR because MediatR 13 and later needs a
paid licence for commercial use, which every generated project would inherit. The old value
`mediatr` now stops with a message explaining how to move an existing project over. `--persistence` is `in-memory`
(default, zero setup), `none` (placeholder-only handlers), `efcore-postgres`, `efcore-sqlserver`,
or `marten` — pass one explicitly to opt into a durable backend, e.g.
`architect-luna new api BillingService --persistence efcore-postgres`. `--architecture` is
`clean-architecture` (default: Api/Application/Domain/Infrastructure, dependency rule pointing
inward — Application never references Infrastructure directly; the concrete DbContext implements
an interface Application owns) or `vertical-slice`. `--framework` is `net10.0` (default and
minimum) or `net11.0` (needs the .NET 11 SDK; `new api` checks first and says so if it's missing).
`--solution-format` is `slnx` (default, the .NET 10+ format) or `sln` (classic, for tools that
can't read `.slnx` yet); formatting, the Dockerfile and every other step work with either.

Every NuGet package a scaffold adds is **pinned to a known-good version for the chosen framework**
(`src/ArchitectLuna.Cli/Scaffolding/TargetFrameworks.cs`), never resolved as "latest" — so a new
package release can't break `new api`, and the same CLI version always produces the same package
graph. Supporting a newer .NET is one new entry in that catalog.

```bash
# Same model, one project instead of four — every slice self-contained under Features/
architect-luna new api BillingService --adapter mediator --persistence efcore-postgres --architecture vertical-slice
```

Run it with the .NET Aspire AppHost every solution gets: it starts the database the persistence
option needs (PostgreSQL for `efcore-postgres`/`marten`, SQL Server for `efcore-sqlserver`, nothing
for `in-memory`/`none`) in Docker, the API with `ConnectionStrings:Default` supplied by Aspire, and
the Aspire dashboard (logs, traces, metrics; open the login link the console prints). Or run the
API alone, or everything with Docker Compose. The generated solution's own `README.md` says the same
for that solution, with its projects and URLs:

```bash
dotnet run --project src/BillingService.AppHost   # database + API + Aspire dashboard
dotnet run --project src/BillingService.Api       # just the API: http://localhost:23627, Swagger at /swagger, health at /health
docker compose up --build                         # API (+ database) as containers
```

Need something outside standard CRUD? Add it directly — bespoke commands/queries don't require an
entity:

```bash
architect-luna add command Invoices VoidInvoice --field Id:Guid --kind update
architect-luna add query Invoices SearchInvoices --param CustomerId:Guid --param Status:string
```

A feature can hold several entities. The first keeps the feature's route; each later one nests
under it with its plural, so `add entity Invoices LineItem ...` serves
`/api/v1/invoices/line-items` and `/api/v1/invoices/line-items/{id}` next to `/api/v1/invoices`. A bespoke
command/query in a feature that has entities gets its own name in the route
(`PUT /api/v1/invoices/{id}/void-invoice`) so it can't shadow CRUD. If two operations would still
claim the same method and route (for example two explicit routes), `generate` stops with a
"route clash" error naming both, instead of producing an API that crashes at runtime.

Generation order is enforced with clear errors: nothing can be added outside a project
(`.architect/model.yaml` must exist), an entity's feature must exist first, entity-backed CRUD
requires the entity (`architect-luna add crud Invoices Invoice` re-synthesizes any missing standard
operations for an *existing* entity, and tells you to create it first otherwise), and duplicates
fail without touching the model.

## One spec, whole solution (`apply`)

Instead of a chain of `new api` / `add ...` / `generate` commands, describe the whole solution in
one YAML spec file and build it with one command:

```yaml
# billing.yaml
solution: BillingService
adapter: mediator                  # mediator | wolverine
persistence: in-memory             # none | in-memory | efcore-postgres | efcore-sqlserver | marten
architecture: clean-architecture   # clean-architecture | vertical-slice
apiStyle: minimal-api              # minimal-api | controllers
apiVersion: 1                      # in every route: /api/v1/... (or none)
framework: net10.0                 # net10.0 | net11.0
solutionFormat: slnx               # slnx | sln
database:
  applyMode: manual                # manual | on-generate | on-startup

features:
  - name: Invoices
    entities:
      - name: Invoice
        fields:
          - CustomerId: Guid               # shorthand: Name: Type
          - name: AmountCents              # long form when a field needs rules
            type: long
            rules: [GreaterThan(0)]
    commands:                              # bespoke only; CRUD comes from the entity
      - name: VoidInvoice
        kind: update
        fields: [Reason: string]
    queries:
      - name: SearchInvoices
        params: [CustomerId: Guid]
```

```bash
architect-luna apply billing.yaml               # creates ./BillingService, generates everything
architect-luna apply billing.yaml -o ~/src      # or put it somewhere else
```

Every option is optional and defaults to what `new api` uses, so the smallest spec is `solution:`
plus `features:`. Mistakes are reported all at once, with the line and the path of the entry
(`features[0].entities[1].fields[2] (line 14): ...`), and nothing is written until the spec is
valid; unknown keys are errors, so a typo never passes silently. A rule that contains a comma
(`InclusiveBetween(1, 10)`) needs quotes inside `[ ]`, or a block list.

**Changing the spec.** Edit the file and run the same `apply` again. New features, entities,
fields, rules, commands and queries are generated; your hand-written code inside
`// <architect:region ...>` blocks is kept (and `apply` warns when the generator's code for a
region you edited has changed, as `generate` does). `apply` prints what was added, changed and
removed. Settings fixed at scaffold time (solution name, adapter, persistence, architecture, API
style, framework, solution format) can't change on an existing solution, and `apply` says so
instead of half-converting it; `apiVersion` and `database.applyMode` can change.

**Removing things.** If the spec drops a feature, entity, field, command or query, `apply` stops
and lists what would go. Re-run with `--allow-removals` to delete the generated files that are no
longer produced; any of them with hand-edited code is copied to `.architect/removed/` first.

**Edits outside protected regions.** `apply` overwrites them, but not silently: `plan` lists the files, and
`apply` copies each one to `.architect/overwritten/` first.

**Existing projects.** `architect-luna spec export` writes `architect.yaml` into the solution root
from the current model (CRUD operations left out, since they come from the entities); from then on,
`architect-luna apply architect.yaml` inside the solution keeps it up to date.

**Samples and guide.** [`samples/`](samples/README.md) holds twenty sample specs, from the smallest
possible one to a five-module commerce system. `samples/regenerate.sh` writes the solutions the tool makes from them to
[`generated-samples/`](generated-samples/README.md) (one is committed), so you can see what every line of a spec turns
into. The [user guide](docs/guide/README.md) covers installation on macOS, Windows and Linux, the
full spec reference, workflows, a cookbook, troubleshooting and known limits.

### Modules and multi-file specs

A real service doesn't fit in one file or one domain (plan
[012](docs/plans/012-modules-split-specs-wolverine-db.md)). The root spec can `include:` files and
folders — a folder means every `*.yaml`/`*.yml` under it — and each included file is **one
feature**, optionally in a **module** (bounded context):

```yaml
# solution.yaml
solution: Commerce
adapter: wolverine
persistence: efcore-postgres
apiStyle: controllers
include:
  - features
```

```yaml
# features/billing/invoices.yaml
module: Billing
name: Invoices
entities:
  - name: Invoice
    fields: [CustomerId: Guid, AmountCents: long]
commands:
  - name: VoidInvoice
    kind: update
    fields: [Reason: string]
```

A module's features are grouped under `Features/{Module}/{Feature}/` (`Commerce.Application.Features.Billing.Invoices...`;
a feature named like its module isn't nested twice), and its routes under `/api/v1/{module}/`
(`/api/v1/billing/invoices`). Entity tables are in the database's default schema (`public` on PostgreSQL; Wolverine's own are in `wolverine`), with one
DbContext/store for the solution, so entity names are unique across modules. Features
without `module:` generate exactly as before. Errors in an included file name that file
(`features/billing/invoices.yaml (line 4): ...`). The internal model is split the same way:
`.architect/model.yaml` holds settings, every feature is `.architect/features/[{module}/]{Feature}.yaml`
(older single-file models are still read, and split on the next save).

With `apiStyle: controllers` there is **one controller per route group**, routed the standard
ASP.NET way:

```csharp
[ApiController]
[Route("api/v1/billing/[controller]")]                      // InvoicesController → /api/v1/billing/invoices
public sealed class InvoicesController : ControllerBase { ... }

[HttpPut("{id}/void-invoice")]                           // the action carries only its own part
public async Task<IActionResult> VoidInvoice(Guid id, VoidInvoiceRequest request, ...)
```

A later entity in the feature gets its own controller nested under it
(`[Route("api/billing/invoices/[controller]")]` on `LineItemsController` →
`/api/v1/billing/invoices/line-items`). `[controller]` is kebab-cased by a generated route-token
transformer, so URLs are identical to the Minimal API style. The dispatcher is constructor-injected
once per controller, which is one file: `Features/{Feature}/{Group}Controller.cs`.
An explicit `route:` that leaves the controller's prefix stays absolute on its action. Minimal API
endpoints get the group as their OpenAPI tag, so Swagger groups the same in both styles.

**Wolverine at the database level.** `adapter: wolverine` with `efcore-postgres`,
`efcore-sqlserver` or `marten` now uses Wolverine's persistence integration: the durable
inbox/outbox lives in the app's own database (`PersistMessagesWithPostgresql`/`...SqlServer`, or
Marten's `IntegrateWithWolverine()`). Handlers open and save their own short-lived context, so they are
marked `[NonTransactional]`; one that also publishes messages enlists its context with
`IDbContextOutbox` (EF Core) or `IMartenOutbox`. The database
must be reachable at startup (Wolverine creates its message tables then). Applies to newly
scaffolded solutions; Program.cs isn't regenerated for existing ones.

**Data access.** Handlers never receive a live `DbContext`. They get a factory (`IDbContextFactory<T>`, or
an Application-owned `I{Solution}DbContextFactory` in Clean Architecture; `DocumentSessionFactory` for
Marten) and open one short-lived context per message, above the protected region. Every context takes the
request context, so saving fills in the audit fields and the `X-Correlation-ID` of the request
(plan [013](docs/plans/013-db-factory-entity-interfaces-formatting.md)). Each entity picks its common behaviour:

```yaml
- name: Customer
  behaviours: [audit, correlation, softDelete]   # default: [audit, correlation]; [] for none
```

The development connection string is in the API's `appsettings.Development.json` (it works for the Docker Compose
and the AppHost database alike). Everywhere else it comes from `ConnectionStrings__Default`, which overrides it.

**Formatting.** `apply` and `generate` finish with `dotnet format`, using the solution's `.editorconfig`:
`_camelCase` fields, no `this.`, sorted usings, no unused ones. `--no-format` skips it.

**Health probes, every scaffold.** `/health/live` (liveness — only a "self" check, never
the database, so an outage doesn't restart every instance), `/health/ready` and `/health/startup`
(checks tagged `ready`, e.g. the database), `/health` as a liveness alias; each answers 200/503
with a JSON list of checks. Point the liveness, readiness
and startup probes of Azure Container Apps, Kubernetes or any other host at them (port 8080). The
image runs as the non-root `app` user. No deployment files are generated: how you deploy is yours.

Samples: eight solutions in this layout (commerce, clinic, logistics, hr, events, helpdesk, billing,
catalog) covering every adapter, persistence provider, architecture and API style — see
[`samples/README.md`](samples/README.md).

**How long it takes.** A first `apply` of `samples/billing/solution.yaml` takes about 17 seconds once NuGet
packages are in your local cache (about 30 seconds on a cold cache, while packages download), and
under 2 seconds with `--no-format`. Scaffolding writes the pinned package references straight into
each project, restores the solution once, and writes generated files in parallel; nearly all the
remaining time is `dotnet format`. With `--no-format` the solution is restored by your first
`dotnet build` instead. To see where time goes, set
`ARCHITECT_LUNA_TIMINGS=1` and every `dotnet` step prints its duration.

**Check and preview before you apply.** `architect-luna validate <spec>` reports every problem
with its line, column and a did-you-mean hint; `architect-luna plan <spec>` (or `apply --dry-run`)
shows what `apply` would create, change or delete and the HTTP endpoints, and writes nothing.
`architect-luna spec init` writes a commented starter spec and an example feature in `features/`: keep one file
per feature. The JSON Schema for specs is
[`schema/architect-luna.spec.schema.json`](schema/architect-luna.spec.schema.json) (also
`architect-luna schema`): with the YAML extension in VS Code, a spec starting with
`# yaml-language-server: $schema=./architect-luna.spec.schema.json` gets autocomplete and hover
help (`spec init` and `spec export` write that line and the schema file for you).

**For AI agents and scripts.** `validate`, `plan` and `apply` take `--json`: stdout is then one
JSON document (`ok`, `exitCode`, `errors[]` with `code`/`path`/`line`/`column`/`suggestion`, and
the command's result) and progress goes to stderr. Exit codes: 0 ok, 1 invalid spec, 2 refused
for safety, 3 failed while running, 64 bad command line. `architect-luna guide` prints the full
usage guide; `AGENTS.md` (Part 1) is the agent's entry point; in Claude Code, the
`architect-luna` skill (`.claude/skills/architect-luna/`) turns a plain-language description into
a spec and a building solution. Every generated solution has its own `AGENTS.md` and `CLAUDE.md`.

## Packs: make generation yours

A pack is a folder of templates (with a `pack.yaml`) that replaces built-in templates, fills hooks
inside them, or adds files per solution, feature, entity, command or query, so a team's patterns
and conventions are generated everywhere without forking the tool. List packs in the spec, from a
local folder (read fresh on every `apply`, so you can prototype) or wherever your team keeps them:
an https address, a git repository, a NuGet feed, Amazon S3 or Azure Blob Storage, private ones
included (sign-in comes from your environment, never the spec). `.architect/packs.lock` pins each
one to an exact commit, version or SHA-256, and `apply` says which pack changed and which files it
shapes. Packs hold templates and settings only; nothing in them runs.

```yaml
packs:
  - source: ./packs/house-rules
  - source: https://packs.example.com/acme-saga-1.2.0.zip
    sha256: 0f355aee...
  - { source: git+https://github.com/acme/packs.git, ref: v1.4.0, path: packs/audit }
  - { source: nuget:Acme.Packs.Logging, version: 2.*, feed: acme }
  - source: s3://acme-packs/naming-1.0.0.zip      # or azblob://account/container/blob.zip
```

`architect-luna packs list | update | pack`. Guide: [docs/packs.md](docs/packs.md); example:
[packs/examples/house-rules](packs/examples/house-rules).

## What `generate` produces

For an `Invoice` entity in an `Invoices` feature, `generate` renders (per adapter) one vertical
slice per command/query. Where those files land depends on `--architecture`:

- **clean-architecture** (default): the command/result/handler/validator/mappings under
  `src/{Solution}.Application/Features/Invoices/...`, the Request/Response DTOs under that same
  slice's `Contracts/` subfolder (`src/{Solution}.Application/Features/Invoices/.../Contracts/`),
  the endpoint under `src/{Solution}.Api/Features/Invoices/...`.
- **vertical-slice**: everything under `src/{Solution}.Api/Features/Invoices/...`.

| Operation | Route | Success | Files |
|---|---|---|---|
| Create | `POST /api/v1/invoices` | `201 Created` + Location | Request, Command, Result, Response, Validator, Handler, Mappings, Endpoint |
| Update | `PUT /api/v1/invoices/{id}` | `200 OK` | Request, Command, Result, Response, Validator, Handler, Mappings, Endpoint |
| Delete | `DELETE /api/v1/invoices/{id}` | `204 No Content` | Command, Result, Handler, Endpoint |
| GetById | `GET /api/v1/invoices/{id}` | `200 OK` | Query, Result, Response, Handler, Mappings, Endpoint |
| GetAll | `GET /api/v1/invoices?page=&pageSize=` | `200 OK` (paged) | Query, Result (wrapped as `PagedResult<T>`), Response, Handler, Mappings, Endpoint |

Handlers return `Result<T>` — not-found, conflict, and validation outcomes are values, not
exceptions — but that internal `Result<T>` is never returned to a client directly. Every endpoint
maps it through centralized `ResultExtensions` (`src/{Solution}.Api/Results/ResultExtensions.cs`:
`ToOkResponse`/`ToCreatedResponse`/`ToNoContentResponse`/`ToErrorResponse`). Success is wrapped in
the standard envelope (`src/{Solution}.Api/Responses/ApiResponse.cs`):

```json
{ "success": true, "payload": { "...": "..." }, "error": null }
```

Every failure is **RFC 7807 Problem Details** (`application/problem+json`, via `AddProblemDetails`),
with the request's `traceId` and `correlationId`:

```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1", "title": "One or more validation errors occurred.", "status": 400,
  "instance": "POST /api/v1/invoices", "errors": { "AmountCents": ["'Amount Cents' must be greater than '0'."] }, "traceId": "...", "correlationId": "..." }
```

**Validation runs in the dispatcher pipeline, never by hand in an endpoint or controller:** Mediator
solutions register a `ValidationBehavior<,>` once (`AddMediator(options.PipelineBehaviors)`),
Wolverine solutions turn on its FluentValidation middleware (`opts.UseFluentValidation()` in
`Program.cs`). A failure throws `ValidationException` before the handler runs, and
`ProblemDetailsExceptionHandler` (an `IExceptionHandler`) returns it as a 400 with per-field
`errors`. Unhandled exceptions, unreadable requests and unknown routes come back as Problem Details
too (`UseExceptionHandler()` + `UseStatusCodePages()`).

**Controllers style** (`apiStyle: controllers`) generates one `[ApiController]` per route group, e.g.
`InvoicesController` with `[Route("api/v1/[controller]")]` (kebab-cased, so `/api/v1/invoices`), holding
that group's commands and queries as actions; a feature's later entities get their own controller. URLs are identical to the Minimal API style.

Failure status codes (all Problem Details): Validation→400, NotFound→404, Conflict→409, Unauthorized→401, Forbidden→403,
anything else→500 — the same mapping regardless of adapter, persistence provider, or `--api-style`.
Endpoints never hand-construct a response envelope; they call one `ResultExtensions` method and
return its result. OpenAPI metadata documents the envelope on success (`.Produces<ApiResponse<T>>(...)`)
and Problem Details on failure (`.ProducesValidationProblem()`, `.ProducesProblem(...)`). Mappings are explicit generated extension methods (`request.ToCommand()`,
`result.ToResponse()`) — no mapping library. `GetAll` is paged out of the box: it binds
`?page=&pageSize=` from the query string (defaults 1/20, capped) and returns a typed
`PagedResponse<T>` (`src/{Solution}.Contracts/Common/PagedResponse.cs`) carrying `items`, `page`,
`pageSize`, `totalCount`, and computed `totalPages`/`hasNextPage`/`hasPreviousPage`, wrapped in the
same `ApiResponse<T>` envelope.

### Runnable against a real database, immediately

Persistence isn't just "compiles" — a generated `efcore-postgres`, `efcore-sqlserver`, or `marten`
solution has a runnable **`src/<Solution>.Migrations`** project that creates and updates its schema; the
AppHost and `docker compose` run it before the API, so there is no manual step. The API itself never
changes the schema, and stops at startup if it is behind. Each provider generates an `AddPersistence` extension (regenerated on
every `generate` so it knows every entity) that wires:

- **EF Core**: the `DbContext` (with `EnableRetryOnFailure` resilience), the schema check and a
  `DatabaseHealthCheck`. `apply` adds an EF Core migration whenever an entity changes, and the
  Migrations project applies them.
- **Marten**: every generated document registered with the store, the schema check and a Marten health
  check. The Migrations project applies Marten's own table changes, then runs your SQL files with
  [grate](https://grate-devs.github.io/grate/).

Solutions created by an earlier version keep changing the schema the way they did.

Two health probes are exposed: `/health` (liveness — the process is up) and `/health/ready`
(readiness — the database is reachable), so an orchestrator can tell "started" from "can serve
traffic". Verified end to end against a live Postgres for MediatR+EF Core (before the switch to Mediator),
Wolverine+Marten, and Wolverine+EF Core (tables auto-created, CRUD, pagination, readiness all green), not just by
`dotnet build`.

If `--persistence` is anything but `none`, `generate` additionally emits a domain/entity class per
entity (`Entities/Invoice.cs` for in-memory and EF Core, `Documents/Invoice.cs` for Marten) and one
solution-level file that every entity shares — `InMemoryStore.cs` for in-memory, a `DbContext` with
a `DbSet<T>` per entity for EF Core (Marten needs neither, since `IDocumentSession` covers every
document type generically). For vertical slice these live under `src/{Solution}.Api/Persistence/`;
for Clean Architecture, entity classes go to `src/{Solution}.Domain/` and the solution-level file
to `src/{Solution}.Infrastructure/`. Under Clean Architecture, Application never references
Infrastructure directly: for in-memory and EF Core, an `I{Solution}DbContext`/`IInMemoryStore`
interface lives in Application (`Persistence/...`) and the concrete class in Infrastructure
implements it — handlers depend on the interface, Program.cs (the Api project's composition root)
wires the concrete type to it. Handler bodies get the storage dependency injected — constructor
injection for Mediator, an extra static-method parameter for Wolverine (its own convention) — and
contain real Save/Find/Remove (in-memory), Add/Find/Remove/SaveChanges (EF Core), or
Store/Load/Delete/Query (Marten) calls instead of a placeholder `throw`.

Every endpoint implements a shared `IEndpointDefinition` interface; `Program.cs` discovers and
maps them by reflection, so it never needs to be regenerated as features grow.

Handler bodies are wrapped in `// <architect:region name="handler-body"> ... // </architect:region>`
markers. Re-running `generate` after you've filled in real logic preserves everything inside the
markers and regenerates everything else — so evolving the model (new fields, a renamed command)
never silently discards your hand-written business logic. When the generator's own code for a
region you've edited changes (say `add field` adds `DueDate`, but your edited Create handler
doesn't set it), your edit is still kept and `generate` prints a warning naming that file and
region, so you know to merge the change by hand. Region tracking ignores whitespace, so running
`dotnet format` over the code doesn't count as an edit.

## Using it from an AI agent (MCP)

`architect-luna-mcp` is an MCP server, so any agent that speaks the Model Context Protocol can
write a spec, validate it, preview the plan, generate the solution and build it, without a
terminal. It runs the CLI's own code in-process and only writes inside the folders it is started
for (`--root`, default the current folder).

```bash
dotnet pack src/ArchitectLuna.Mcp -o ./nupkg
dotnet tool install -g architect-luna-mcp --add-source ./nupkg

claude mcp add architect-luna -- architect-luna-mcp          # Claude Code, this project
```

Claude Desktop (`claude_desktop_config.json`):

```json
{ "mcpServers": { "architect-luna": { "command": "/Users/you/.dotnet/tools/architect-luna-mcp", "args": ["--root", "/Users/you/code"] } } }
```

Tools: `get_guide`, `get_schema`, `list_samples`, `get_sample`, `init_spec`, `write_spec`,
`validate_spec`, `plan`, `apply`, `export_spec`, `build_solution`; resources for the guide, schema
and samples. Streamable HTTP: `architect-luna-mcp --http` serves `http://127.0.0.1:5199/mcp`.
Everything else (every tool's arguments, other clients, timeouts): [docs/mcp.md](docs/mcp.md).

## The UI

`ArchitectLuna.Ui` is a small Razor Pages app for browsing and editing a model without the CLI:
point it at a solution root (the directory containing `.architect/model.yaml`) and it shows the
model's features/entities/commands/queries with their inferred routes, offers a form to add a new
entity (same validation/collision rules as `add entity`), and a button that shells out to the built
CLI to run `generate`. Run it with `dotnet run --project src/ArchitectLuna.Ui`.

## Repo layout

```
src/
  ArchitectLuna.Cli                  Spectre.Console.Cli commands: new, add, generate, apply,
                                      spec export
  ArchitectLuna.Core                 Intent Model (IR), naming, route inference, validation,
                                      manifest, protected-region merging, solution spec files
                                      (Spec/: load, build model, diff, export) — no framework knowledge
  ArchitectLuna.Templates            Scriban .sbn templates (embedded resources) + engine
  ArchitectLuna.Adapters.Mediator    IFrameworkAdapter implementation for Mediator (MIT, source-generated)
  ArchitectLuna.Adapters.Wolverine   IFrameworkAdapter implementation for Wolverine
  ArchitectLuna.Persistence.InMemory IPersistenceGenerator for the zero-setup in-memory store
                                      (the `new api` default — no NuGet package, no database)
  ArchitectLuna.Persistence.EfCore   IPersistenceGenerator for EF Core (Postgres + SQL Server)
  ArchitectLuna.Persistence.Marten   IPersistenceGenerator for Marten (Postgres document DB)
  ArchitectLuna.Ui                   Razor Pages model viewer/editor, built directly on Core
  ArchitectLuna.Mcp                  architect-luna-mcp: MCP server (stdio + HTTP) over the CLI's
                                      own services, for AI agents (docs/mcp.md)
tests/
  ArchitectLuna.Core.Tests           Fast xUnit unit tests, one folder per category: Naming,
                                      Routing, ModelValidation, CrudSynthesis, ProtectedRegions,
                                      Manifest, GenerationOrdering, YamlRoundTripping, Spec
  ArchitectLuna.Template.Tests       In-memory snapshot/structure tests over the GeneratedFile
                                      records (no file/process I/O): production foundation,
                                      Program.cs shape, slice file sets, layer placement and
                                      leak checks, status-code policy — both architecture profiles
  ArchitectLuna.Mcp.Tests            Fast tests for the MCP server: workspace guard, tools, and
                                      the real server over stdio with the official MCP client
  ArchitectLuna.EndToEnd.Tests       Slow xUnit tests that shell out to the real built CLI and run
                                      `dotnet build` on generated output — adapter x persistence
                                      combinations in both layouts, generation-ordering CLI error
                                      paths, protected-region regeneration, and a `dotnet test`
                                      run of one generated solution's own test suite, and
                                      SpecApplyTests (both sample specs applied, re-applied, built),
                                      SampleGalleryTests (every sample regenerated, compared, built)
samples/                             Sample specs + the solutions generated from them (regenerate.sh)
_bmad-output/                        BMAD planning and sprint tracking (PRD, epics, stories,
                                      sprint-status.yaml)
docs/guide/                          User guide: getting started, spec reference, workflows,
                                      cookbook, troubleshooting, known limits, templates
docs/requirements/                   The requirement documents this implementation tracks
.github/workflows/ci.yml             Paused (manual runs only, for now). Fast-test job + E2E job, plus a
                                      scaffold/generate/build smoke matrix across every adapter x
                                      persistence x architecture combination (one representative
                                      cell also runs the generated solution's tests)
```

Targets **.NET 10**. Build with `dotnet build ArchitectLuna.slnx`, test the fast suites with
`dotnet test tests/ArchitectLuna.Core.Tests`, `dotnet test tests/ArchitectLuna.Template.Tests` and
`dotnet test tests/ArchitectLuna.Mcp.Tests`,
or everything (including the slow end-to-end suite) with `dotnet test ArchitectLuna.slnx`.

## Contributing / working with AI agents

Every non-trivial change follows the structured workflow in `docs/workflow/feature-workflow.md`:
classify complexity (S/M/L), auto-plan complex work as a document in `docs/plans/`, implement
against the plan, and verify across the adapter × persistence matrix. `AGENTS.md` (Part 2) is the
entry point for any AI coding agent; in Claude Code, the `/feature` skill drives the whole workflow.
Recurring change types (new adapter, new persistence provider, CLI command, template change) have
step-by-step checklists in `docs/workflow/checklists/`.

## Status

M1–M4 are done: every adapter × persistence × architecture combination generates a compiling,
production-ready solution end to end, verified by actually scaffolding and building sample
projects (automated in `ArchitectLuna.EndToEnd.Tests`, not just eyeballed by hand). Entity-driven
CRUD synthesis, a zero-setup in-memory persistence provider (the `new api` default), real EF
Core/Marten persistence, Clean Architecture (now the default layout),
one-spec builds (`apply`: a whole solution from one YAML spec, safe to re-apply — Sprint 1,
`_bmad-output/`), Mediator as the MIT-licensed default dispatcher, the full production foundation (Result pattern, entity behaviour interfaces, user-context/date-time abstractions,
correlation-ID + exception middleware, mapping layer, extension-method startup — see
`docs/requirements/001-implementation-architecture.md`), the three-tier test strategy
(Core unit / Template snapshot / EndToEnd — see `docs/requirements/002-testing-layer.md`), a CI
pipeline, and a model-editing UI are all implemented. See `docs/ROADMAP.md` for what's next
(`adapter switch`, EF Core migrations, additional adapters, publishing the packaged tool to a
real feed).
