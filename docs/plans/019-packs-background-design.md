> **Background, kept for reference (copied 2026-12-23 from branch `claude/project-thread-bupy9l`,
> commit `649dc51`).** This is the template-packs design written on 2026-12-22. Plan 019 builds on it
> and supersedes its numbering: its "plan 008", stories 3.1–3.18 and "Epic 4" are now plan 019 and
> Epic 14. Its language parts (neutral spec, second stack, decision 2 and 6) are parked by plan 018.
> Its spike code stayed on that branch. Story and decision numbers below are the old ones.

# Plan 008: Template packs and a language-neutral core

- **Status:** Draft (design and spike; not yet built). Waiting on Martin's answers to "Decisions to confirm".
- **Complexity:** L (new extension seam, changes under `ArchitectLuna.Core/Generation/`, spec and
  model schema changes, touches every adapter and persistence provider)
- **Author:** Claude (design thread, 2026-12-22)
- **Date started:** 2026-12-22
- **Checklist used:** none fits; this plan defines the checklist future packs will use
- **Stories:** `008-sprint-3-stories.md` (on branch `claude/project-thread-bupy9l`; now Epic 14 in `_bmad-output/planning-artifacts/epics.md`) (proposed Epic 3 for Sprint 3,
  Epic 4 after it). Not yet merged into `_bmad-output/` tracking.
- **Builds on:** plan 007 (spec file and `apply`), Sprint 2's JSON Schema and `plan` command.

## Summary

Today ArchitectLuna is a .NET generator with its extension points compiled in: two adapters and
five persistence providers chosen by hard-coded `switch` statements, 11 Scriban templates, and
about 3,700 lines of C# (adapters, persistence generators, scaffolder) that build the rest of the
output, mostly as strings. Nobody outside this repo can
change what it generates without forking it.

After this plan, ArchitectLuna is an **engine plus packs**. The engine (today's `ArchitectLuna.Core`,
made language-neutral) reads the spec, builds the model, plans every output file, renders templates
and writes files safely (manifest, protected regions, removal guard). Everything that knows a
language or framework lives in a **pack**: a versioned folder of templates and declarative settings.
Today's .NET output becomes the first built-in pack, `dotnet-api`, with byte-identical output. A
team builds its own "core framework" as an **extension pack** that `extends: dotnet-api`: it can
replace a template, fill a named hook inside one, add new files, and add new kinds of spec elements,
without copying the base pack. Projects pin their packs in a lock file with a content hash, so the
same spec, lock and tool version always produce the same bytes. Java and Python arrive later as new
stack packs on the same engine.

## What was asked

From Martin (2026-12-22), restated as requirements this design is checked against:

| # | Requirement |
|---|---|
| R1 | Teams can build their own templates and core frameworks **on top of** ArchitectLuna, without forking it. |
| R2 | New kinds of generated work can be designed **without breaking existing output**. |
| R3 | Output stays **static, deterministic code generation** (no runtime magic, same input gives same files). |
| R4 | The core is **not language-specific**: .NET now, Java, Python and others later. |
| R5 | Existing .NET behaviour carries over (this plan adds: with zero change to generated output). |
| R6 | Upgrades are safe: a new tool or pack version never silently changes or breaks a project. |
| R7 | People drive the CLI from an AI tool (Claude Code and similar) to start projects that follow a team's conventions from day one. |
| R8 | Later, **modules** bring many different libraries into a project, each with its packages, wiring and code. |

## How it works today

Pipeline (plan 007): spec file → `SpecLoader` → `SpecModelBuilder` (synthesizes CRUD) → Intent
Model (`.architect/model.yaml`) → two phases:

1. **Scaffold, once** (`SolutionScaffolder`): shells out to `dotnet new sln`, `dotnet sln add` and
   `dotnet add package`; writes `.csproj`, `Directory.Build.props`, foundation code, Dockerfile,
   README and docs with `File.WriteAllText`. These files are **not** in the manifest, so they can
   never be upgraded or pruned.
2. **Generate, repeatable** (`GenerationRunner`): for each feature, the persistence generator and the
   adapter return `GeneratedFile` records; `FileWriter` merges protected regions and records paths
   and region hashes in `.architect/manifest.json`. Then optional `dotnet format` and `dotnet ef`.

Where the generated text comes from:

| Source | Size | Overridable from outside? |
|---|---|---|
| Scriban templates (`ArchitectLuna.Templates/Templates/{Mediator,Wolverine,Shared}`) | 11 files: messages, handlers, validators, endpoints, controllers, records, mappings | No (embedded resources) |
| Adapters build render models full of C# fragments (dispatch calls, HTTP attributes, usings) | ~1,000 lines | No |
| Persistence generators emit C# with raw string literals and `StringBuilder` (EF Core, Marten, in-memory, none) | ~1,190 lines | No |
| `FoundationFiles`, `InfrastructureFiles`, `ProjectFiles`, `ProgramCsBuilder`, `TestProjectScaffolder` | ~1,560 lines | No |
| `dotnet new sln`, `dotnet sln add`, `dotnet add package`, `dotnet format` | depends on the installed SDK | No, and not deterministic |

### Where .NET leaks into the core and the spec

| Place | Leak | Consequence for R4 |
|---|---|---|
| Spec: field `type` | C# type names (`Guid`, `long`, `string?`) | A Java or Python pack can't read the same spec. |
| Spec: field `rules` | FluentValidation call text (`GreaterThan(0)`, `MaximumLength(3)`) | Rules are code in one library's syntax. |
| Spec: top-level options | `adapter`, `persistence`, `framework: net10.0`, `solutionFormat`, `apiStyle` | Options of one stack sit in the universal schema. |
| `ArchitectModel` | `PersistenceProvider` and `ApiStyle` are closed C# enums; `Namespace`; `SolutionLayout` enum | Adding a provider means editing Core. |
| `Core/Generation` | `GenerationContext` hard-codes four targets (Api, Application, Domain, Infrastructure) with C# root namespaces; `HandlerBinding` is a C# statement plus one DI dependency; `RequiredPackages` are NuGet ids | The "neutral" seam is shaped like a .NET Clean Architecture solution. |
| `Core/Naming/DefaultValidationRules` | Switches on `"Guid"`, `"decimal"`, `"string"`, emits FluentValidation text | Validation defaults are C#-only. |
| `ProtectedRegionMerger` | Regex fixed to `// <architect:region …>` | Python (`#`) and XML (`<!-- -->`) files can't have regions. |
| `NamingConventions` | Fine: casing helpers are neutral | Keep; packs choose which casing to apply. |
| `RouteInference`, `CrudSynthesizer`, `SpecDiff`, `ManifestPruner` | Neutral (HTTP routes, CRUD shape, diffs, file safety) | Keep in the engine as they are. |
| CLI registries (`AdapterRegistry`, `PersistenceRegistry`) | Hard-coded `switch` over concrete types | No discovery; no third-party additions. |

Spike finding (see "Spike" below): rendering and writing are interleaved, so a template that fails
halfway through a run leaves a half-updated solution. The new pipeline renders everything first.

## The proposed shape

```
              spec.yaml + packs.lock
                       │
┌──────────────────────▼───────────────────────────────────────────────┐
│ ENGINE (ArchitectLuna.Core + template host) — knows no language      │
│  load spec → resolve packs → build model → validate → PLAN → render  │
│  all in memory → write (regions, manifest, prune) → optional steps   │
└──────────────────────┬───────────────────────────────────────────────┘
                       │ asks packs for: options, types, rules, naming,
                       │ comment syntax, layouts, templates, hooks
   ┌───────────────────┼──────────────────────────────┐
   ▼                   ▼                              ▼
 stack pack          extension pack(s)             project overrides
 dotnet-api          acme-core extends dotnet-api   .architect/pack/ (optional,
 (built in)          acme-billing extends acme-core  a pack scoped to one repo)
 later: java-spring, python-fastapi
```

Terms:

- **Pack**: a versioned folder with `pack.yaml`, `templates/`, optional `schema/` and `tests/`.
- **Stack pack**: a pack that defines a language and stack (types, rules, naming, comment syntax,
  layouts, base templates). Exactly one per project. `dotnet-api` is the first.
- **Extension pack**: a pack that `extends` a stack pack or another extension pack, and adds or
  overrides. Any number per project, applied in order.
- **Template id**: the stable name of a template, like `dotnet-api/validator`. Overrides target ids,
  never file paths, so the base pack can move files without breaking anyone.
- **Slot**: a named place in a base template that collects contributions from many packs in a
  stable order (packages, DI registrations, middleware, config). Modules plug in through slots.
- **Module**: an opt-in pack that brings one library into a project (see "Modules").
- **Hook**: a named, usually empty partial that a base template includes at a deliberate extension
  point (for example `dotnet-api/hooks/handler-before-save`). Filling a hook changes one spot
  without copying the whole template. Hooks are the main tool against fork drift.
- **Render model**: the data a template sees. Built by the engine, versioned, published as JSON
  Schema. It is the public API between the engine and every pack.
- **Lock**: `.architect/packs.lock`, the exact pack versions and content hashes a project uses.

## The engine (language-neutral core)

Responsibilities, all free of language knowledge:

1. **Spec and model**: load the spec, read stack options as an opaque bag validated by the stack
   pack's options schema, synthesize CRUD, keep pack-defined elements (below) under
   `extensions.{packId}`.
2. **Pack resolution**: read `packs:` and the lock, load packs from the cache, check compatibility,
   build the layer stack.
3. **Planning**: turn model plus packs into a list of planned files: output path, template id, the
   pack that won it, ownership mode, and the render-model scope (solution, feature, entity, command,
   query, or a pack element). This is the list Sprint 2's `plan --json` should print.
4. **Rendering**: Scriban, sandboxed (no file, network or environment access), strict variables for
   pack templates, templates resolved by id through the layers, `include` resolved the same way.
   Everything is rendered in memory before anything is written.
5. **Writing**: protected regions (comment syntax from the pack, per file extension), manifest v2,
   removal guard and backups, all unchanged in spirit from plan 007.
6. **Post-steps**: commands a pack declares (`dotnet format`, `black`, `mvn spotless:apply`), run
   only when asked, and outside the determinism promise (see "Determinism").

What leaves Core: `PersistenceProvider` and `ApiStyle` enums (become pack options),
`DefaultValidationRules` (becomes the stack pack's rule map), the fixed four-target
`GenerationContext` (becomes pack-declared layouts), `HandlerBinding` and `RequiredPackages` (become
render-model data that `dotnet-api` templates use).

### Code inside packs

The built-in `dotnet-api` pack keeps C# code (today's adapters and persistence generators) as
**render-model enrichers**: code that computes data, not text. A team pack is **declarative only**
in version 1: templates, hooks, YAML maps and JSON schemas. Reasons: a pack from a git URL would
otherwise run arbitrary code on every developer machine, and declarative packs are portable to any
future language. If teams later need logic Scriban can't express, the route is an out-of-process
enricher (JSON in, JSON out over stdin/stdout), not loading their assemblies. See "Decisions".

## Pack format

```
acme-core/
  pack.yaml
  templates/
    hooks/handler-before-save.sbn
    validator.sbn                     # overrides dotnet-api/validator
    events/integration-event.cs.sbn   # new template
  schema/
    options.schema.json               # optional: pack options
    elements.schema.json              # optional: new spec elements and attributes
  tests/
    basic.spec.yaml                   # fixture spec
    expected/basic/...                # expected output, checked by `packs test`
  README.md
```

```yaml
# pack.yaml
id: acme-core
version: 1.4.0                       # semantic version of this pack
description: Acme's house framework on top of the .NET API stack.
engine: ">=1.0 <2.0"                 # ArchitectLuna engine versions this pack works with
renderModel: 1                       # render-model contract version the templates were written for
extends:
  id: dotnet-api
  version: "^1.2"                    # base pack versions this pack works with

options:                             # new options, defaults and allowed values (merged into the spec schema)
  auditing: { type: boolean, default: true }

templates:
  - override: dotnet-api/validator   # replace a public base template, keep its output path and scope
    path: templates/validator.sbn
  - fill: dotnet-api/hooks/handler-before-save
    path: templates/hooks/handler-before-save.sbn
  - id: acme-core/integration-event  # a brand-new template
    path: templates/events/integration-event.cs.sbn
    for: entity                      # solution | feature | entity | command | query | acme-core/event
    when: options.auditing           # optional condition over options and the scoped model
    output: "{{ layout.domain.path }}/Events/{{ entity.name | pascal }}Changed.cs"
    ownership: generated             # generated | scaffold-once | merge-regions
    public: true                     # other packs may override this id

elements:                            # new kinds of work (see below)
  schema: schema/elements.schema.json

# stack packs only:
stack:
  language: csharp
  comments: { ".cs": "//", ".csproj": "<!-- -->", ".yml": "#" }
  naming: { type: pascal, member: pascal, parameter: camel, file: pascal, folder: pascal }
  types:   { uuid: Guid, int32: int, int64: long, decimal: decimal, string: string, bool: bool, date: DateOnly, datetime: DateTimeOffset }
  typeAliases: { Guid: uuid, long: int64, int: int32 }        # spec v1 compatibility
  rules:   { required: "NotEmpty()", maxLength: "MaximumLength({{ value }})", min: "GreaterThanOrEqualTo({{ value }})", email: "EmailAddress()" }
  layouts:
    clean-architecture: { api: "src/{{ solution }}.Api", application: "src/{{ solution }}.Application", domain: "src/{{ solution }}.Domain", infrastructure: "src/{{ solution }}.Infrastructure" }
    vertical-slice:     { api: "src/{{ solution }}.Api", application: "src/{{ solution }}.Api", domain: "src/{{ solution }}.Api/Persistence", infrastructure: "src/{{ solution }}.Api/Persistence" }
  postSteps:
    format: { run: ["dotnet", "format", "{{ solution_file }}", "--verbosity", "quiet"], optional: true }
```

### Ownership modes

| Mode | Behaviour | Today's equivalent |
|---|---|---|
| `generated` | Rewritten every run; protected regions kept; pruned when no longer planned | Slices, persistence files |
| `scaffold-once` | Written when missing, then the project's; tracked in the manifest so an upgrade can show a diff and offer to refresh it | Foundation files, csproj, README (untracked today) |
| `merge-regions` | Only the named regions are written into an existing file | New; for files teams own but want a generated block in |

### New kinds of work (R2)

A pack adds spec vocabulary with a JSON schema, namespaced by the pack, so it can never clash with
the base or another pack:

```yaml
# in a project's spec, with acme-core installed
features:
  - name: Invoices
    entities:
      - name: Invoice
        acme-core/audited: true          # attribute on an existing element
        fields: [...]
    acme-core/events:                    # a new element list
      - name: InvoicePaid
        payload: [InvoiceId: uuid, PaidAt: datetime]
```

The engine validates these against the pack's schema (composed into the spec schema Sprint 2 is
building), stores them in the model under `extensions`, and plans templates declared `for:
acme-core/event` once per element. Core never interprets them.

## Modules (R8) and use from AI tools (R7)

Added 2026-12-22 after Martin described where this is going: people use the CLI from an AI tool
such as Claude Code to start projects that follow a convention from the first commit, and later
"modules" bring in many different libraries.

### A module is a small pack that plugs one library into a project

A module is an extension pack with `kind: module`. It is opt-in per project, does one job, and
composes with other modules. Examples for `dotnet-api`: `serilog-seq` (logging to Seq),
`otel` (OpenTelemetry traces and metrics), `redis-cache`, `masstransit-rabbitmq`, `hangfire`,
`auth-entra-id`, `stripe`. A module can:

- add **packages** with pinned versions (per framework where the stack needs it),
- add **wiring** into shared files: DI registrations, middleware, `Program.cs` lines,
  configuration sections in `appsettings.json`, `docker-compose` services, health checks,
- add **templates** (new files, per solution, feature, entity or its own spec elements),
- add **options** and spec vocabulary (for example `cache: { ttl: 5m }` on a query),
- declare what it **requires** and **conflicts with** (`masstransit-rabbitmq` requires a stack
  version; `serilog-seq` conflicts with another logging module).

```yaml
# spec.yaml
stack: dotnet-api@1
modules:
  - id: otel
  - id: redis-cache
    options: { connectionName: cache }
  - source: git+https://github.com/acme/luna-modules.git#v2.0.0&path=acme-auth
```

```yaml
# a module's pack.yaml (excerpt)
id: redis-cache
kind: module
version: 1.0.0
extends: { id: dotnet-api, version: "^1.0" }
conflicts: [memory-cache]
packages:
  - { id: Microsoft.Extensions.Caching.StackExchangeRedis, version: "10.0.1", project: infrastructure }
contributions:
  - slot: dotnet-api/slots/infrastructure-services     # many modules can add to the same slot
    path: templates/register-redis.sbn
    order: 100
  - slot: dotnet-api/slots/appsettings
    path: templates/appsettings-redis.json.sbn
  - slot: dotnet-api/slots/docker-compose-services
    path: templates/compose-redis.yml.sbn
templates:
  - id: redis-cache/cached-query-decorator
    for: query
    when: query.extensions["redis-cache"].cache
    output: "{{ layout.application.path }}/Features/{{ feature.name }}/{{ query.name }}/{{ query.name }}Cache.cs"
```

### What modules add to the design

One thing is new: **slots**. A hook (above) is filled by one pack, and the last one wins. A slot
collects contributions from every pack that adds to it, in a stable order (by `order`, then pack
id), so five modules can each add a DI registration or a package without overwriting one another.
The base pack declares slots at the places libraries plug in: package lists per project, service
registrations per layer, middleware pipeline, endpoint mapping, configuration sections, compose
services, health checks, environment variables and README sections. Package versions from all
modules are merged and checked: the same package at two different versions is an error naming both
modules.

Modules also need **dependency resolution**: `requires` and `conflicts` are checked before anything
is rendered, and the lock records each module like any other pack.

Everything else is reused: versioning, the lock, sources, ownership, the removal guard. Removing a
module from the spec removes its files and its slot contributions through the same `--allow-removals`
guard, so a module can be taken out as cleanly as it was added.

### Use from AI tools

The CLI is the contract an AI agent drives, so every pack and module must be discoverable and
checkable without reading its source:

- `architect-luna modules list --json` and `packs list --json`: id, version, one-line purpose,
  options with their schema, what it conflicts with.
- The spec JSON Schema (Sprint 2) is composed from the stack, packs and modules in use, so an agent
  can validate a spec it wrote before applying it.
- `plan --json` (Sprint 2) shows per file which pack or module will write it, so an agent can explain
  a change before making it.
- Every pack and module ships a short `README.md` written for both people and agents, and Sprint 2's
  Claude skill learns "pick a stack, add modules, apply".

### Does this change the six decisions?

No. It confirms them:

1. **Declarative only** still holds: a module is packages, slot contributions and templates. That is
   also what makes modules safe to pull from git and easy for an AI agent to reason about.
2. **Neutral spec**: modules use the same neutral types and add their own namespaced options.
3. **Lock file**: matters more with many modules; each one is pinned with its hash.
4. **No `dotnet add package`**: matters more too, because package lists merged from many modules
   must come out the same every time, which only works when the tool writes the project files.
5. **Sources**: modules use the same built-in, folder and git sources.
6. **Order**: slots are added to Sprint 3 (story 3.18) because the base pack must declare them while
   it is being turned into templates; a first set of modules is proposed as Epic 5.

## Layering and overrides

1. Layer order: stack pack, then extension packs in spec order, then the optional project pack in
   `.architect/pack/`. Later layers win.
2. A template is resolved by id: the last layer that overrides or fills it wins. `include` inside a
   template resolves through the same layers, so a base template picks up a team's hook.
3. An extension pack may override or fill only ids the base marks `public` (all templates and hooks
   of `dotnet-api` start public; internal ones are marked as such). Overriding a private or unknown
   id is an error, not a silent no-op (the spike already enforces the "unknown" half).
4. Two packs planning the same output path is an error unless the later one overrides the earlier
   template that owns it.
5. An extension pack cannot turn off manifest tracking, protected regions or the removal guard, and
   cannot write outside the solution root.
6. Pack templates render in strict mode: a misspelt variable stops the run with the pack, file, line
   and name (proved by the spike).

## Versioning and compatibility

- **Semantic versions** for every pack, the engine and the render model.
- A pack's **public surface** is: its public template and hook ids, its options, its element
  schema, and the render-model version it targets. Removing or renaming any of these, or changing
  what a hook receives, is a major version.
- **Engine range** (`engine:`) and **base range** (`extends.version`) are checked before anything is
  rendered, with a message that says which pack needs which version.
- **Render model**: published as JSON Schema per version (`renderModel: 1`). The engine can serve
  the previous major version through an adapter layer for one engine major, so team packs get a
  deprecation window instead of a break.
- `architect-luna packs check` runs every check above, parses all templates and renders the pack's
  fixtures in strict mode. `packs test` compares fixture output with `tests/expected/`, so a team
  pack has CI against a new base version before anyone upgrades.

## Discovery and pinning

```yaml
# spec.yaml
stack: dotnet-api@1                   # spec v1 files mean dotnet-api implicitly
packs:
  - source: ./packs/acme-core                                        # local folder (relative to the spec)
  - source: git+https://github.com/acme/luna-packs.git#v1.4.0&path=acme-core
  # later: nuget:Acme.Luna.Core@1.4.0, npm:@acme/luna-core@1.4.0, a Luna registry
```

`apply` (or `packs restore`) resolves each source to an exact version and content, copies it into a
user cache (`~/.architect-luna/packs/{id}/{version}-{hash}`) and writes:

```yaml
# .architect/packs.lock (committed with the project)
lockVersion: 1
engine: 1.0.0
packs:
  - id: dotnet-api
    version: 1.0.0
    source: builtin
    contentHash: sha256:…
  - id: acme-core
    version: 1.4.0
    source: git+https://github.com/acme/luna-packs.git#v1.4.0&path=acme-core
    resolved: 3f2c9e1…          # commit
    contentHash: sha256:…
```

Rules: generation reads only locked content. If a local folder pack's content no longer matches its
hash, `apply` stops and says so; `packs update [id]` re-resolves, shows which generated files would
change (Sprint 2's `plan`), and rewrites the lock. Git refs are resolved to commits once. After
`packs restore`, generation works offline.

### Determinism (R3)

Promise: the same spec, the same `packs.lock` and the same engine version produce byte-identical
files, on any OS. To keep it:

- No subprocess output becomes generated content: the solution file and project files are rendered
  from templates (today `dotnet new sln` and `dotnet sln add` write the `.sln`, with random project
  GUIDs; `.slnx` has none). Package versions come from the pack's pinned table (already pinned per
  framework in `TargetFrameworks`).
- Templates use LF line endings; hashes are computed on normalised text.
- Post-steps like `dotnet format` are opt-in and outside the promise. Fingerprints and region
  hashes stay whitespace-insensitive (as since plan 006) so a formatter can't make a file look
  hand-edited.

## Spec and model changes

Spec v2 (Epic 4, after the pack engine). A v1 spec keeps working forever.

```yaml
specVersion: 2
solution: BillingService
stack: dotnet-api@1
options:                              # validated by the stack pack's options schema
  adapter: mediator
  persistence: in-memory
  architecture: clean-architecture
  apiStyle: minimal-api
  framework: net10.0
  solutionFormat: slnx
packs:
  - source: ./packs/acme-core
features:
  - name: Invoices
    entities:
      - name: Invoice
        fields:
          - CustomerId: uuid
          - name: AmountCents
            type: int64
            rules: [required, { min: 1 }]
          - name: Currency
            type: string
            rules: [{ maxLength: 3 }]
          - name: Reference
            type: string
            rules: [{ raw: "Matches(\"^INV-\")" }]   # stack-specific escape hatch, flagged as not portable
```

Neutral types: `uuid, string, bool, int32, int64, decimal, float64, date, time, datetime, duration,
bytes`, each optionally nullable (`string?`). Neutral rules: `required, minLength, maxLength,
min, max, pattern, email, url, oneOf`, plus `raw` for stack-specific text.

Model and manifest: `model.yaml` gains `schemaVersion: 2` (finally using the field the roadmap
reserved for this), with `stack`, `options` and `extensions`. The manifest gains, per file, the pack
id and version, template id, ownership mode and content fingerprint. Both migrate from version 1 on
the first run, in place, with a backup.

## How a new language plugs in

A new stack pack supplies: language id, comment syntax per extension, naming rules, type map, rule
map, layouts, base templates (including the build files: `pom.xml`, `pyproject.toml`), pinned
dependency versions, and optional post-steps. The engine, spec format, CRUD synthesis, routes,
manifest, regions and removal guard are reused unchanged. If a stack needs something the engine
doesn't offer, that is a signal the engine is still .NET-shaped, and the fix goes in the engine.

**Java sketch, `java-spring`:** options `persistence: jpa-postgres | in-memory`, `build: maven |
gradle`, layouts `layered` (`controller/`, `service/`, `repository/` under
`src/main/java/{{ package_path }}`) and `hexagonal`. Types `uuid: UUID, int64: long, decimal:
BigDecimal, datetime: OffsetDateTime`. Rules become Jakarta Bean Validation annotations: `required:
"@NotNull"`, `maxLength: "@Size(max = {{ value }})"`, `email: "@Email"`. Same Scriban templates,
`//` regions. A `CreateInvoiceController.java` template iterates `command.fields` exactly as the C#
endpoint template does today.

**Python sketch, `python-fastapi`:** options `persistence: sqlalchemy-postgres | in-memory`.
Naming `file: snake, member: snake, type: pascal`. Types `uuid: UUID, int64: int, decimal: Decimal,
datetime: datetime`. Rules become Pydantic `Field(...)` arguments: `maxLength: "max_length={{ value
}}"`, `min: "ge={{ value }}"`. Regions use `#`: `# <architect:region name="handler">`. Build file
`pyproject.toml` from a template with pinned versions; optional post-step `ruff format`.

Both sketches show why rules must be neutral in the spec: the same `{ maxLength: 3 }` becomes a
method call in C#, an annotation in Java and a keyword argument in Python.

## .NET becomes the first pack, with zero output change (R5)

A strangler migration, guarded by a golden corpus:

1. **Golden corpus first.** Render the full option matrix (2 adapters × 5 persistence providers × 2
   layouts × 2 API styles = 40 combinations) for both sample specs and a few edge specs, in memory
   with formatting off, and check in a SHA-256 per file. Any byte change fails the build. Files
   produced by `dotnet new sln` are excluded until step 5 makes them deterministic.
2. **Wrap.** Add `pack.yaml` to `ArchitectLuna.Templates` declaring the existing 11 templates by id,
   the options and the layouts; replace the two registries with a pack catalog. Adapters and
   persistence generators become the pack's enrichers. Output identical.
3. **Move text into templates**, one group per story: foundation and infrastructure files,
   persistence code, then the C# fragments adapters put into render models. Each move keeps the
   golden corpus green. Add public hooks at the points teams are most likely to customise.
4. **Track scaffold-once files** in the manifest, so later pack versions can offer upgrades.
5. **Render the solution and project files** instead of calling `dotnet new sln`, `dotnet sln add`
   and `dotnet add package`. For `.sln`, project GUIDs become derived from the project path: this is
   the one intended output change, documented when it ships.

The built-in pack's files stay where they are (`src/ArchitectLuna.Templates/`), so no big move
commit is needed.

## Migration and backwards-compatibility rules

1. A spec without `specVersion` is v1 and means `stack: dotnet-api` with today's top-level options.
   It is never rejected for being old.
2. C# type names and FluentValidation rule text stay accepted for `dotnet-api`, as type aliases and
   `raw` rules. `spec export` writes v2 only once Epic 4 ships.
3. A project with no `packs:` and no lock behaves exactly as today; the lock is created on the first
   `apply` with the built-in pack pinned.
4. `model.yaml` v1 and `manifest.json` v1 are upgraded in place on first run, with the old files
   copied to `.architect/backup/`.
5. Updating the tool never changes a project's output by itself: the built-in pack version is in the
   lock, and a newer built-in pack is applied only through `packs update dotnet-api`, which shows the
   file diff first.
6. Removing a pack from the spec is a removal: it goes through the existing `--allow-removals` guard
   and backs up hand-edited files.
7. Template ids, hook ids and options of `dotnet-api` are public API from its 1.0.0; changes follow
   semantic versioning with one major version of deprecation warnings.

## Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Moving ~3,700 lines of string-building C# into templates changes whitespace or ordering | Silent output drift for existing users | Golden corpus over the whole matrix before the first move; one group per story |
| The render model becomes a public contract too early | Every engine change breaks team packs | Version it (`renderModel: 1`), publish JSON Schema, keep v1 small, mark the first release experimental, support the previous major for one engine major |
| Scriban renders unknown variables as empty text | Team pack bugs reach generated code unnoticed | Strict variables for pack templates (spike proves it), `packs check`, `packs test` |
| Fork drift: teams copy whole templates to change one line | Base fixes never reach them | Hooks at likely extension points; `packs check` warns when an overridden base template changed since the pack's last test |
| Untrusted packs from git | Code execution on developer machines | Declarative-only team packs; Scriban sandbox; no file, network or environment access from templates |
| Subprocess output and formatters break determinism | Same spec, different bytes | Render solution and project files; formatters opt-in and outside the promise; normalised hashes |
| Designing "neutral" without a second language | The neutral model is still .NET-shaped | Build a small second stack (Epic 4, story 4.6) before calling the render model 1.0 |
| Half-written solution when a template fails | Broken working tree | Render everything in memory, then write (story 3.4) |
| Overlap with Sprint 2 (`plan`, `--json`, JSON Schema) | Merge conflicts, two planners | Sprint 3 builds on Sprint 2's branches once merged; `plan` becomes the engine's planning step and gains pack and template columns |
| Too much at once | Sprint 3 doesn't finish | Tracks are independent; Epic 4 (neutral spec, second language) is deliberately after Sprint 3 |

## Decisions to confirm (Martin)

1. **Team packs are declarative only** (templates, hooks, YAML, JSON Schema). No custom C# or other
   code inside a team pack in version 1; only the built-in packs carry code.
2. **The spec moves to neutral types and rules** (`uuid`, `int64`, `{ maxLength: 3 }`) in spec v2,
   while today's C# names and FluentValidation text stay accepted for .NET forever.
3. **Packs are pinned in `.architect/packs.lock` with a content hash**, and a project's output only
   changes when the lock changes. This includes the built-in `dotnet-api` pack, so a tool upgrade
   alone never changes output.
4. **ArchitectLuna stops calling `dotnet new sln`, `dotnet sln add` and `dotnet add package`** during
   `apply` and writes those files from templates. The one visible change: `.sln` project GUIDs become
   stable instead of random. `dotnet format` stays optional.
5. **Sources in Sprint 3 are built-in, local folder and git.** NuGet, npm and a registry come later.
6. **Sprint 3 focuses on packs for .NET (Epic 3); the neutral spec and a second language follow as
   Epic 4**, with a small Python pack as the proof.

## Spike (on this branch, marked SPIKE in the code)

Question: can a template from a folder outside the tool replace one built-in template, with every
other generated file byte-identical, and fail loudly when the pack is wrong?

What was built (small, to be replaced by stories 3.2 and 3.3, not extended):

- `Core/Packs/TemplatePack.cs`: reads `pack.yaml` (`id`, `version`, `extends`), loads
  `templates/{Group}/{File}`, rejects unknown templates and bad manifests, computes a SHA-256 over
  normalised content; `WorkspacePacks` reads `.architect/packs.yaml` (a list of folder paths).
- `Templates/ITemplateProvider.cs`, `LayeredTemplateProvider.cs`: later packs win, built-in as
  fallback; pack templates render with Scriban strict variables (`TemplateEngine.Render(…, strict)`).
- Adapters take an optional `ITemplateProvider`; `AdapterRegistry.Resolve` passes it through;
  `GenerationRunner` loads packs and prints each with its content hash.
- `tests/ArchitectLuna.Template.Tests/Packs/TemplatePackSpikeTests.cs`: 13 tests.

Results (2026-12-22):

- No packs: output byte-identical for both adapters and both API styles. All existing fast tests
  still pass (Core 117, Template 210 including the 13 new ones).
- `apply samples/billing.yaml`, then a pack overriding `Shared/Validator.cs.sbn`, then `generate`:
  exactly the 7 validator files changed, the manifest did not, and the solution built with 0 errors.
- A misspelt variable in the pack template stopped `generate` with
  `Shared/Validator.cs.sbn(7,15): The variable or function 'validator_nme' was not found`.
- Removing the pack and running `generate` again restored every file to the original bytes.
- Found: the failing run had already written earlier files before the template error (rendering and
  writing are interleaved). Story 3.4 fixes this.

Try it: add `.architect/packs.yaml` with `packs: [ { path: ../my-pack } ]` to a generated solution,
put a `pack.yaml` and `templates/Shared/Validator.cs.sbn` in `my-pack`, run `architect-luna generate`.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | Pack model, loader, lock, compatibility checks, planner, manifest v2, parameterised regions, spec v2; loses .NET enums and rule defaults (Epic 4) |
| `ArchitectLuna.Templates` | Becomes the template host plus the built-in `dotnet-api` pack (`pack.yaml`, all templates, hooks) |
| `ArchitectLuna.Adapters.*`, `ArchitectLuna.Persistence.*` | Become `dotnet-api` enrichers; their C# text moves into templates |
| `ArchitectLuna.Cli` | Pack catalog replaces registries; `packs` verb (`list`, `restore`, `update`, `check`, `test`, `new`); scaffolder writes solution and project files from templates |
| `ArchitectLuna.Ui` | None in Sprint 3 |
| Tests | Golden corpus; pack engine tests in Core.Tests; pack override and hook tests in Template.Tests; E2E for an extension pack and a git pack |
| Docs | Pack authoring guide, render-model reference, ARCHITECTURE pipeline update, AGENTS.md invariants (packs), ROADMAP |

## Invariant check

- [x] Adapter parity preserved: hooks and overrides apply to shared templates for both adapters; the
  golden corpus covers both.
- [x] Core stays framework-free, and becomes language-free (this plan tightens invariant 2).
- [x] Adapters do no file I/O: packs are read by the engine; adapters only see templates.
- [x] Protected regions survive regeneration, now with per-extension comment syntax.
- [x] `HandlerBinding` single-dependency cap respected (moves into `dotnet-api`'s render model unchanged).
- [x] Template gotchas handled: the built-in pack still embeds with `WithCulture="false"`; async
  handlers and Wolverine `CancellationToken` stay in the base templates, and the golden corpus pins them.

New invariants proposed for AGENTS.md once Epic 3 lands: (7) same spec, lock and engine version give
byte-identical output; (8) team packs contain no executable code; (9) a pack template may only
override or fill public ids.

## Out of scope

- NuGet, npm and registry pack sources; pack signing (later).
- Building actual modules (proposed Epic 5); Sprint 3 only adds slots and module resolution.
- Out-of-process enrichers for team packs (only if declarative packs prove too limited).
- Three-way merge when upgrading `scaffold-once` files (Sprint 3 tracks them and shows a diff).
- Non-API project kinds (workers, front ends), though the planner does not assume HTTP.
- The UI (`ArchitectLuna.Ui`) learning about packs.

## Outcome (fill in at delivery)

- Spike committed on `claude/project-thread-bupy9l`. Design awaiting confirmation.
