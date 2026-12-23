# Agent Guide — ArchitectLuna

Instructions for any AI coding agent (Claude, Copilot, Cursor, Codex, …) and any person new to
this repo. There are two jobs you might be here for:

- **Using ArchitectLuna** to build or change a .NET API solution from a spec file: read Part 1.
- **Changing ArchitectLuna itself** (the generator): read Part 2.

---

# Part 1: Using ArchitectLuna

`architect-luna` turns one YAML **spec file** into a complete .NET API solution (projects,
entities with full CRUD, validation, endpoints, persistence, tests, a .NET Aspire AppHost, Docker,
a README and docs) and keeps it up
to date when the spec changes. The full usage guide ships inside the tool:
**`architect-luna guide`** (source: `src/ArchitectLuna.Cli/Guide/architect-luna-guide.md`). In
Claude Code, the **`architect-luna` skill** (`.claude/skills/architect-luna/`) turns a
plain-language description into a spec and a building solution.

## Running the CLI

- Installed tool: `architect-luna <command>` (see README, *Installing*).
- From this repo, no install: `dotnet run --project src/ArchitectLuna.Cli -- <command>`, or build
  once (`dotnet build ArchitectLuna.slnx`) and run
  `dotnet src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll <command>`.
- Needs the .NET 10 SDK. Every command has `--help` with examples.

## Using it as an MCP server

If your agent speaks MCP and has `architect-luna-mcp` connected (see `docs/mcp.md`), use its tools
instead of the shell: `get_guide`, `init_spec`/`write_spec`, `validate_spec`, `plan`, `apply`,
`build_solution` (also `get_schema`, `list_samples`, `get_sample`, `export_spec`). Same results as
`--json` below (`ok`, `exitCode`, `errors[]` with line/column/path/suggestion), same guardrails:
`allowRemovals: true` only when the person asked for the removal. The server only reads and
writes inside its `--root` folders.

Connect it: Claude Code `claude mcp add architect-luna -- architect-luna-mcp`; Claude Desktop
`{"mcpServers": {"architect-luna": {"command": "<full path>/architect-luna-mcp", "args": ["--root", "<folder>"]}}}`;
any client: stdio command `architect-luna-mcp --root <folder>`, or `architect-luna-mcp --http`
and `http://127.0.0.1:5199/mcp`.

## The workflow

```bash
architect-luna spec init solution.yaml --solution BillingService   # starter spec + JSON Schema beside it
architect-luna validate solution.yaml --json      # every error with line, column, path, code, suggestion
architect-luna plan solution.yaml --json          # what apply would do; writes nothing
architect-luna apply solution.yaml --json         # create or update the solution
dotnet build BillingService && dotnet test BillingService
```

Loop on `validate` until it exits 0, read `plan`, then `apply`. With `--json`, stdout is exactly
one JSON document (`command`, `ok`, `exitCode`, `errors[]` with `code`/`path`/`line`/`column`/
`suggestion`, plus command-specific fields); progress goes to stderr.

**Exit codes:** 0 ok · 1 invalid spec (fix it) · 2 refused for safety (removal without
`--allow-removals`, fixed setting changed, target folder taken) · 3 failed while running (missing
SDK, `dotnet` failure) · 64 bad command line. `plan` exits with the code `apply` would.

## The spec format in one screen

```yaml
# yaml-language-server: $schema=./architect-luna.spec.schema.json
solution: BillingService            # required, a C# name; everything else has a default
adapter: mediator                   # mediator | wolverine
persistence: in-memory              # in-memory | none | efcore-postgres | efcore-sqlserver | marten
architecture: clean-architecture    # clean-architecture | vertical-slice
apiStyle: minimal-api               # minimal-api | controllers (one [ApiController] per route group)
framework: net10.0                  # net10.0 | net11.0
solutionFormat: slnx                # slnx | sln
database: { applyMode: manual }     # manual | on-generate | on-startup
# include: [features]               # optional: more features, one per file, in files/folders beside the spec
# packs: [{ source: ./packs/house-rules }]   # optional: team templates (docs/packs.md); folder, https, git+, nuget:, s3://, azblob://

features:
  - name: Invoices                  # plural; routes /api/v1/invoices
    entities:                       # each gets Create/Update/Delete/GetById/paged GetAll + an Id
      - name: Invoice
        fields:
          - CustomerId: Guid                                       # shorthand
          - { name: AmountCents, type: long, rules: [GreaterThan(0)] }   # long form for rules
          - DueDate: DateOnly?                                     # ? = optional
          - { name: Reference, type: string, index: true }         # index: true for a field you search by
          # rename keeping the data: { name: NewName, type: <same>, renamedFrom: OldName }
          # a string's MaximumLength(n) also sizes its column (varchar(n))
    commands:                       # bespoke only (CRUD comes from entities)
      - { name: VoidInvoice, kind: update, fields: [Reason: string] }   # create | update | delete | action
    queries:
      - { name: SearchInvoices, params: [CustomerId: Guid] }
```

**Write one file per feature:** settings and `include: [features]` in `solution.yaml`, each feature in
`features/<feature>.yaml` or `features/<module>/<feature>.yaml` with the same keys as an entry above. Inline
`features:` is for throwaway specs, or when the person asks for a single file.

**Packs** (`docs/packs.md`) change what is generated: a team's templates replace built-in ones by id,
fill hooks, or add files, and a pack can add its own spec keys (`<pack id>/<name>`, such as
`luna-saga/sagas:` on a feature; each pack's README lists them; `validate` checks them). Only add a pack the person asked for; never edit `.architect/packs.lock` by
hand (`architect-luna packs update` accepts pack changes); a pack template that fails stops `apply`
before anything is written, so fix the template it names.

The JSON Schema is `schema/architect-luna.spec.schema.json` (or `architect-luna schema`); it is
generated from the same definition the loader uses. Samples: `samples/`.

## Guardrails

- **Never pass `--allow-removals`** unless the person asked to remove those features, entities,
  fields, commands or queries; show them `plan --allow-removals` first. Hand-edited files are
  backed up to `.architect/removed/`, but generated code is deleted.
- **Don't hand-edit generated code outside protected regions** (`// <architect:region name="...">`
  … `// </architect:region>`): it is overwritten on the next `apply`/`generate` (`plan` lists such
  edits; copies go to `.architect/overwritten/`). Change the spec
  instead. Region contents (handler bodies and the like) are kept.
- **Don't edit `.architect/model.yaml` or `.architect/manifest.json`** in a spec-driven solution.
- **Fixed settings** (solution, adapter, persistence, architecture, apiStyle, framework,
  solutionFormat) can't change on an existing solution; a change means a new solution.
- Rename a field with `renamedFrom: <OldName>` (same type): the migration renames the column. Rename an entity the same
  way (`- name: NewName` with `renamedFrom: OldName`, in the same feature, with `references:`/`returns:` changed to the
  new name): the migration renames the table and hand-written regions move to the renamed files. Without it a rename is a
  removal plus an addition, and the data is dropped. Stale-region warnings from `apply` need a manual merge.
- In bespoke handlers, build an entity's result with `XResult.From(entity)` / `.Select(XResult.Projection)` so they keep
  compiling when the entity changes. `apply` warns `migration-not-added` when the solution doesn't build; fix it and
  apply again.

## Verifying output

`apply` succeeding is not the finish line: run `dotnet build` and `dotnet test` on the solution
(`apply --json` lists both under `next`). Optionally `dotnet run --project src/<Name>.AppHost`
(starts the database in Docker, the API and the Aspire dashboard) or `dotnet run --project
src/<Name>.Api`, and open `http://localhost:5080/swagger` (Development) or `/health`. Every
generated solution carries its own `README.md` (projects and how to run them), `AGENTS.md` and
`CLAUDE.md` with these rules.

---

# Part 2: Changing ArchitectLuna

## What this project is

A CLI code generator for .NET APIs: a solution spec file (`architect-luna apply`, see
`docs/plans/007-spec-file-apply.md`) or a chain of `add` commands builds a YAML Intent Model
(`.architect/model.yaml`), which is rendered into vertical-slice APIs through two seams — `IFrameworkAdapter` (Mediator/Wolverine) and
`IPersistenceGenerator` (EF Core Postgres/SQL Server, Marten). `ArchitectLuna.Mcp` serves the same
spec workflow to AI agents over MCP by calling the CLI's services in-process (`docs/mcp.md`,
`docs/plans/009-mcp-server.md`); a change to `validate`/`plan`/`apply` results shows up there too.
Read `README.md` and
`docs/ARCHITECTURE.md` before changing anything; `docs/ROADMAP.md` lists planned work.

## The workflow — follow it for every change

**`docs/workflow/feature-workflow.md`** defines the required process:

1. **Intake** — restate the goal; read the bounding docs.
2. **Classify** — S/M/L against the rubric. Automatic **L** (full plan doc required): new
   adapter/provider/CLI verb, any change under `ArchitectLuna.Core/Generation/`, model-schema
   changes, anything spanning the adapter × persistence matrix.
3. **Plan** — L: copy `docs/workflow/templates/feature-plan.md` to `docs/plans/NNN-slug.md` and
   complete it *before writing code*. M: same sections inline. Recurring change types have
   ready-made checklists in `docs/workflow/checklists/` (new adapter, new persistence provider,
   CLI command, template change) — use them instead of improvising.
4. **Implement** — in plan-step order; keep the plan doc updated when reality diverges.
5. **Verify & deliver** — see commands below; update docs made stale; fill the plan's Outcome
   section; commit to a feature branch, never `main`.

## Sprints and stories (BMAD)

Work is planned and tracked in the BMAD Method layout under `_bmad-output/` (see its `README.md`):
requirements in `planning-artifacts/prd.md`, epics and stories in `planning-artifacts/epics.md`,
the live tracker in `implementation-artifacts/sprint-status.yaml`, one file per story next to it,
and a record of what landed in `implementation-artifacts/sprint-N.md`. When you work a story, move
its status as you go (`ready-for-dev` → `in-progress` → `review` → `done`), fill its Dev Agent
Record, and add the commit to the sprint record. L-sized design still goes in `docs/plans/`.

## Build & test

```bash
dotnet build ArchitectLuna.slnx                    # always
dotnet test tests/ArchitectLuna.Core.Tests        # fast suite — Core/naming/model/merge changes
dotnet test tests/ArchitectLuna.Mcp.Tests         # fast MCP server suite — changes to src/ArchitectLuna.Mcp
                                                  # or to the CLI services it calls (SpecApplier, SpecReports)
dotnet test tests/ArchitectLuna.Template.Tests    # fast in-memory snapshot suite — any change to
                                                  # generated-output shape (templates, adapters,
                                                  # foundation files, Program.cs); includes the
                                                  # golden corpus (tests/golden/, story 14.1)
tests/golden/update.sh                            # accept an intended change to generated output
                                                  # (review the tests/golden/*.txt diff, say why
                                                  # in the commit)
dotnet test ArchitectLuna.slnx                     # full incl. slow E2E (scaffolds + builds real
                                                  # solutions across adapter × persistence matrix)
                                                  # — required for template/adapter/provider/CLI changes
```

Targets .NET 10. E2E tests shell out to the real `dotnet` CLI.

## Non-negotiable invariants

(Details and rationale: `docs/workflow/feature-workflow.md` §Stage 4, `docs/ARCHITECTURE.md`.)

1. Both adapters produce the identical HTTP surface — shared endpoint templates, shared
   `RouteInference`. Behavior added to one adapter is added to the other.
2. `ArchitectLuna.Core` never references Mediator/Wolverine/EF Core/Marten/Scriban. Only the CLI
   registries (`AdapterRegistry`, `PersistenceRegistry`) know concrete names.
3. Adapters return `GeneratedFile` records; only `FileWriter` writes files.
4. Protected regions (`// <architect:region ...>`) must survive regeneration.
5. `HandlerBinding` injects at most one dependency.
6. Template gotchas: new `.sbn` embedded resources need `WithCulture="false"`; handlers are
   unconditionally `async`; Wolverine handlers declare `CancellationToken` explicitly.
7. Packs (`docs/plans/020-packs-foundation.md`): templates render through `TemplateCatalog` by id;
   a new built-in template or hook goes in `BuiltInPack` (ids and hooks are public API). A spec with
   no `packs:` produces byte-for-byte the same output (golden corpus). Where packs come from is
   `ArchitectLuna.PackSources` (plan 023): a store is one `IPackSource` in `PackSourceRegistry`;
   sign-in only from the environment, every remote pack pinned in the lock. Packs carry no executable
   code, and a failing template writes nothing. Pack spec keys, `handler.services`, `registrations.*`
   and `packages:` (plan 024) exist only when a spec uses packs: no-pack output stays byte-identical.

## Conventions

- Code style: match surrounding code; see `docs/PATTERNS.md`.
- Commits: describe the behavior change; reference `docs/plans/NNN-*.md` when one exists; small
  coherent commits.
- Completed roadmap items move to **Done** in `docs/ROADMAP.md` as part of the change, not later.
