# Plan 016: Reusable modules from a core repo, in any language

- **Status:** Parked 2026-12-23. Martin put C# production readiness first; see
  [plan 018](018-csharp-production-ready.md) for what of this plan is scheduled (markers) or kept as
  plumbing, and what waits. The decisions at the end are not needed until languages or modules resume.
- **Complexity:** L (spec format, resolver, generation pipeline, language seam)
- **Author:** Claude Opus 5.6
- **Date started:** 2026-12-22
- **Stories:** Epic 5 (modules), Epic 3 (languages) and Epic 6 (markers for generated code) in
  `_bmad-output/planning-artifacts/epics.md`
- **Builds on:** [plan 012](012-modules-split-specs-wolverine-db.md) (modules, `include`), Epic 3 in
  `_bmad-output/planning-artifacts/epics.md` (language-neutral core, stories 3.1–3.10)

## The goal

A team keeps its own modules (billing, bookings, identity, auditing) in one **core repo**. Any
solution imports the ones it needs by name and version, and Luna generates them in that solution's
language. A fix or feature is made once, in the core repo, and each solution takes it when it
chooses to upgrade.

## How it will work

### 1. The core repo

```
core-modules/
  billing/
    module.yaml                 # what the module is, its settings, what it needs
    features/                   # the normal feature files: entities, commands, queries
      invoices.yaml
      payments.yaml
    csharp/                     # one folder per language it supports
      handlers/PayInvoice/efcore.cs
      handlers/PayInvoice/marten.cs
      sql/001_invoice_number.sql
    typescript/                 # added when it is needed
      handlers/PayInvoice/...
    tests/                      # behaviour every language must pass (see "Testing")
  identity/
    module.yaml
```

```yaml
# billing/module.yaml
name: Billing
version: 1.2.0
description: Invoices, payments and overdue reminders.
luna: ">=1.0"                       # versions of the tool that can read it
requires:
  - { module: customers, version: "^1.0" }
settings:
  currency: { type: string, default: ZAR }
  overdueDays: { type: int32, default: 30 }
languages:
  csharp:
    mode: source                    # generated into the solution (see "Two ways to reuse code")
    persistence: [efcore-postgres, efcore-sqlserver, marten]
```

`features/` uses the same format as a solution's spec, so a module can start life inside a
solution and be moved out.

### 2. The solution

```yaml
solution: RentalService
modules:
  - source: github.com/your-org/core-modules/billing
    version: 1.2.0
    settings: { overdueDays: 14 }
  - source: ../core-modules/identity       # a local folder, while working on the module itself
features:
  - name: Bookings                         # the solution's own features, next to the modules
    entities:
      - name: Booking
        fields:
          - { name: InvoiceId, type: uuid, references: Billing.Invoice }
```

### 3. What `apply` does

1. **Resolve.** Read each module's `module.yaml`, then whatever those require. Two incompatible
   versions of one module is an error that names who asked for each.
2. **Fetch.** Get that exact version from git, with the user's own git sign-in, into a local cache.
3. **Lock.** Write `architect.lock`: source, version, commit and content hash. Later applies use the
   lock, so everyone and every pipeline gets the same code. A tag that was moved is reported, not
   used.
4. **Merge.** Add the module's features to the model under `module: Billing`, exactly as if they
   were in the solution's spec. From here on it is today's pipeline: validation, CRUD, routes,
   protected regions, `plan`, migrations.
5. **Generate**, using the module's handler bodies for the solution's language and persistence where
   it has them, and the normal stub where it doesn't. `plan` lists those stubs under
   `handlersToWrite`.

### 4. Upgrading

Change the version and run `plan`. It shows what the new version adds, changes and removes, before
anything is written. Removals still need `--allow-removals`.

A handler the team has edited keeps the team's version. When the module's own version of that
handler also changed, `plan` says so: this is the "stale region" report that exists today.

### 5. Commands and MCP tools

| Command | Does |
|---|---|
| `module add <source> [--version]` | Adds it to the spec, resolves and locks |
| `module list` | Imported modules, versions, and newer ones |
| `module update <name>` | Moves the lock; shows the plan |
| `module new <name>` | Starts a module folder in a core repo |
| `module test` | Generates a throwaway solution for each supported combination, builds it and runs its tests |

Each gets an MCP tool, so an agent can be asked to "add our billing module".

## Two ways to reuse code

| | `mode: source` | `mode: package` |
|---|---|---|
| Where the code is | Generated into the solution | A NuGet, npm or Maven package |
| Can a team change it? | Yes, in protected regions | No, only through settings and extension points |
| How a fix arrives | Upgrade, review the diff | Upgrade the package version |
| Good for | Business modules: billing, bookings | Things that must be the same everywhere: auth, auditing |

A module chooses its mode per language. Start with `source`, because it is what Luna already does.

## How languages fit

The spec says *what*. A **language pack** says *how* for one language: its types, names, file
layout, comment style, frameworks, persistence and project scaffolding. Today's Mediator, Wolverine,
EF Core and Marten code becomes the C# pack. This is Epic 3.

A module is therefore written once as a spec, plus one folder per language for the parts that can't
be generated. Importing it into a language it has no folder for still works: entities, CRUD, routes,
validation and storage are generated, and its custom handlers become stubs to write.

### What has to change first

| Today | Problem for another language | Becomes | Story |
|---|---|---|---|
| `Guid`, `long`, `DateTimeOffset?` | C# type names | `uuid`, `int64`, `datetime?` | 3.1 |
| `GreaterThan(x => x.StartDate)` | FluentValidation source code | `greaterThan: StartDate` | 3.2 |
| `adapter: wolverine` | Names a .NET library | Valid values come from the language pack | 3.3, 3.4 |
| Namespaces and projects in `GenerationContext` | .NET layout | Logical layers the pack maps | 3.5 |
| `// <architect:region>` | Not a comment in Python | The pack's comment syntax | 3.6 |
| `HandlerBinding.Body` in C# | Handler code of one language | Owned by the pack | 3.7 |

The C# spellings stay valid as aliases, so no existing spec breaks. **The neutral names should be
settled before the first shared module is published**, because every module written with C# names
is one to convert later.

### Packs that live outside the tool

Packs start built in. When the C# and one other pack both work through the same interface, a pack
can become a separate program: Luna sends it the validated model as JSON and gets back files. Then
a TypeScript pack can be written in TypeScript, and released on its own schedule. Luna keeps
writing the files, so protected regions, `plan` and backups work the same for every language.

## Rules that keep it safe

- **A module never runs code during `apply`.** It holds specs, source files and SQL, and no scripts.
  Its handlers run only when the team runs its own solution.
- **An external language pack does run code**, so it must be installed on purpose and is pinned in
  the lock by hash. A spec or a module can't pull one in.
- **Only listed sources.** A solution can set `moduleSources` to the hosts or organisations it trusts.
- **No secrets.** Settings go into generated code. A setting that is a secret declares the name of an
  environment variable instead of a value.
- **Clear ownership.** A module owns its entities. Others link to them with `references` and can't
  add fields to them. Extra data goes in the solution's own entity.
- **No clashes.** Names are checked across modules (`Billing.Invoice`), and routes already sit under
  `/api/v1/billing`.
- **Database changes** come from the entities, as they do for any feature, in the solution's own
  Migrations project. A module's own SQL is copied there: into grate's `Scripts` for Marten, or an
  EF Core migration for EF Core.

## Testing

- **In the core repo:** `module test` on every change, over each language and persistence option
  that `module.yaml` claims to support.
- **Across languages:** `tests/` describes behaviour over HTTP (call, expected status and body), so
  one set of tests checks every language's version. It extends the conformance suite of story 3.9.
- **Versions:** removing or changing a field, route or setting needs a new major version. `module test`
  compares with the previous release and fails if the version number doesn't say so.

## Order of work

| Step | Delivers | Needs |
|---|---|---|
| 1 | Neutral type and rule names, C# names as aliases (3.1, 3.2) | |
| 2 | `modules:` from a local folder or git, lock file, settings, `module add/list/update` (5.1–5.3) | 1 |
| 3 | Modules bring handlers and SQL (`mode: source`), links between modules, `module new/test` (5.4–5.6) | 2 |
| 4 | Pilot: move one real module out of an existing solution and use it in two (5.7) | 3 |
| 5 | `mode: package` (5.8) | 4 |
| 6 | C# becomes a language pack behind one interface (3.3–3.8) | 1 |
| 7 | A second language passes the same tests (3.9, 3.10), with the pilot module | 4, 6 |
| 8 | Packs as separate programs (3.11) | 7 |

Markers for generated code (Epic 6) can be done at any point. Their file header should come before step 3,
so that imported code says which module and version it came from.

Steps 2–5 are useful with .NET alone. Steps 6–8 don't have to wait for 5.

**Left out until something needs it:** a module registry or marketplace (git tags are enough), a
module overriding another module's entities, and several versions of one module in one solution.

## Decisions needed

1. **Which module is the pilot?** Recommended: a business module you already have twice, such as
   billing, because it exercises entities, custom handlers and database changes.
2. **Which second language?** Epic 3 says TypeScript. Java or Python would also prove the seam.
3. **Neutral names now?** Recommended: yes, as step 1. The alternative is C# names in the first
   modules, and converting them later.
4. **Where does the core repo live, and who approves a release?** Luna only needs a git address.

## Verification plan

Per step: the unit and end-to-end suites pass, every existing sample generates the same output, and
an existing solution without `modules:` is unchanged by `apply`. Step 4 is done when one change in
the core repo reaches two solutions through a version bump, with their hand-written code intact.

## Outcome

Filled in when done.
