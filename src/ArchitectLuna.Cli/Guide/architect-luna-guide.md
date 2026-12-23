# ArchitectLuna usage guide

`architect-luna` generates complete .NET API solutions from a YAML **spec** (settings in one file,
**one file per feature** beside it): projects,
entities with full CRUD, validation, endpoints, persistence, tests, Docker and docs. Change the
spec and run it again to update the solution; hand-written code in protected regions is kept.

This guide is written for people and for AI agents. Print it any time with
`architect-luna guide`. The JSON Schema for spec files: `architect-luna schema`.

## The workflow

```bash
architect-luna spec init solution.yaml --solution BillingService   # 1. starter spec + features/ (optional)
architect-luna validate solution.yaml                                # 2. check it, writes nothing
architect-luna plan solution.yaml                                    # 3. preview, writes nothing
architect-luna apply solution.yaml                                   # 4. build or update the solution
dotnet build BillingService && dotnet test BillingService           # 5. verify
```

- `apply` creates `<spec folder>/<solution>/` the first time (`--output <folder>` puts it
  elsewhere). If the spec sits inside an existing solution (next to `.architect/`), it updates that
  solution.
- Running `apply` again after editing the spec updates the solution: new things are generated,
  changed things are regenerated, hand-edited regions are kept.
- `plan` (or `apply --dry-run`) prints exactly what `apply` would do and exits with the code `apply`
  would exit with, so `plan` exiting 0 means it is safe to apply.

If a command in this guide is unknown, the tool is out of date. `architect-luna --version` and
`architect-luna-mcp --version` (the MCP server) should print the same version; update both together with
`dotnet tool update --global <name>`.

## For agents: machine-readable output

Add `--json` to `validate`, `plan` or `apply`. stdout then holds exactly one JSON document and
everything else (progress, warnings) goes to stderr. Every result has:

```json
{ "command": "apply", "ok": true, "exitCode": 0, "errors": [] }
```

Each error has `code` (stable, see below), `message`, `text` (one readable line) and, when it
comes from the spec file, `path` (like `features[0].entities[1].fields[2]`), `line` and `column`
(1-based), and `suggestion` (the closest valid key or value for a typo).

- `validate --json` adds `solution`, `settings`, `summary` (counts), `endpoints`,
  `handlersToWrite`.
- `plan --json` adds `action` (`create`, `update` or `none`), `wouldApply`, `root`, `settings`,
  `changes` (`added`/`changed`/`renamed`/`removed`), `endpoints` (`method`, `route`, `feature`, `operation`,
  `kind`, `entity`) and `files` (`scaffold`, `create`, `regenerate`, `delete` with `handEdited`,
  `keptRegions`, `staleRegions`, `overwrittenEdits`: files whose edits outside a region would be lost,
  `leftovers`: files no longer generated that stay because they may hold hand-written code, `moved`: `from`/`to`,
  hand-edited files of a renamed entity whose regions go to the file with the new name).
- `apply --json` adds `action`, `root`, `settings`, `changes`, `files` (`generated`: a count;
  `removed`: a list of `path`/`backup`; `staleRegions`: a list; `overwrittenEdits`:
  a list of `path`/`backup`; `leftovers`; `moved`: a list of `from`/`to`/`backup`), `migration` (the EF Core migration it added: `name`,
  `losesData`, `message`; `name` is null when it couldn't be added, and `message` says what to do) and
  `next` (the build and test commands to run).
- All three list `warnings`, in the same shape as `errors`: things that don't stop anything (exit code
  stays 0) but probably need fixing, such as `unknown-type`.
- All three list `handlersToWrite`: bespoke commands and queries whose handler body is still the
  generated stub (see *What you get*). One you have written is no longer listed. `validate` looks for
  the solution next to the spec; without one, and for a feature file on its own, it lists them all.

### Exit codes

| Code | Meaning | What to do |
|---|---|---|
| 0 | OK (for `plan`: `apply` would go ahead) | Continue. |
| 1 | The spec, or the model it describes, is invalid | Fix every error listed, run `validate` again. |
| 2 | Refused for safety | Read the errors: a removal needs `--allow-removals`, a fixed setting changed, or the target folder is taken. |
| 3 | Failed while running | A missing .NET SDK, a failing `dotnet` call or a generation error. Read stderr. |
| 64 | Bad command line | Unknown command or option, missing argument. See `--help`. |

### Error codes

| Code | Meaning |
|---|---|
| `yaml-syntax` | The file isn't valid YAML (line given). |
| `not-a-mapping` | The file isn't a mapping with at least `solution:`. |
| `unknown-key` | A key the spec doesn't have; `suggestion` names the likely one. |
| `required` | A required key (`solution`, a `name`, a field `type`) is missing. |
| `invalid-name` | Not a valid C# name (letters, digits, `_`, not starting with a digit). |
| `invalid-value` | An option value that isn't allowed; `suggestion` names the likely one. |
| `retired-value` | A value that used to be allowed (for example `adapter: mediatr`); the message says what replaced it. |
| `wrong-shape` | A list where a mapping was expected, or the other way round. |
| `invalid-field` | A field that isn't `Name: Type`, `"Name:Type"` or a name/type mapping. |
| `invalid-include` | An `include:` entry that doesn't exist or is outside the spec's folder, or a spec passed as text that uses `include:`. |
| `model-invalid` | The spec is well formed but describes an invalid model: duplicates, a delete command with fields, two operations on one route. For a duplicate or clash, the line is the last one written. |
| `unknown-type` | Warning: a field or param type the tool doesn't know. Fix the typo (`suggestion`), or ignore it if the type is your own. |
| `unknown-rule` | Warning: not a FluentValidation rule. Fix the typo (`suggestion`), or ignore it if it is your own extension method. |
| `database-needs-update` | Warning: the entities change in an EF Core solution from before the Migrations project existed, so nothing updates its tables. |
| `migration-not-added` | Warning from `apply`: the entities changed but the EF Core migration couldn't be added, usually because the solution doesn't build (a handler of yours). Fix the errors listed, then run `apply` again: it adds the migration then. |
| `existing-rows-filled` | Warning (EF Core): a new required field, or an optional one made required, on a table that may have rows. The message says what those rows get ('' or 0), or that a required link fails the migration. Give it a `default:`, or keep it optional. |
| `column-shortened` | Warning (EF Core): a string field gets a `MaximumLength`, or a smaller one, so the migration sizes its column down and fails if a stored value is longer. Shorten those values first, or keep the longer limit. |
| `migration-pending` | Warning from `plan`/`apply`: an earlier `apply` couldn't add its migration; this run tries again. |
| `spec-not-found` | The spec file doesn't exist. |
| `target-exists` | The target folder exists but isn't an ArchitectLuna solution. |
| `fixed-setting-changed` | The spec changes a setting fixed at scaffold time (see below). |
| `removal-needs-flag` | The spec removes something. The message says what goes and what happens to its data; re-run with `--allow-removals` (MCP: `allowRemovals: true`) if that is intended. |
| `retired-adapter` | The existing solution uses a retired adapter. |
| `sdk-missing` | The .NET SDK for the spec's `framework` isn't installed (a warning in `validate`). |
| `dotnet-failed` | A `dotnet` command failed while scaffolding. |
| `generation-failed` | Generation stopped; see stderr. |
| `pack-invalid` | A pack in `packs:` can't be used: a bad `pack.yaml`, an id it may not override or fill, an option it doesn't have, a failed download or a SHA-256 that doesn't match. Nothing was written. |
| `packs-not-locked` | `--locked`: a pack differs from `.architect/packs.lock`. Run `packs update` to accept it on purpose. |
| `template-failed` | A template failed to render (the message names the pack, file, line and element), or two templates write one path. Nothing was written. |

## The spec file

```yaml
# yaml-language-server: $schema=./architect-luna.spec.schema.json
solution: BillingService            # required: a C# name
adapter: mediator                   # mediator | wolverine
persistence: in-memory              # in-memory | none | efcore-postgres | efcore-sqlserver | marten
architecture: clean-architecture    # clean-architecture | vertical-slice
apiStyle: minimal-api               # minimal-api | controllers
apiVersion: 1                       # the version in every route (/api/v1/...), or none
framework: net10.0                  # net10.0 | net11.0
solutionFormat: slnx                # slnx | sln
database:
  applyMode: manual                 # manual | on-generate | on-startup

features:
  - name: Invoices                  # plural; routes start at /api/v1/invoices
    entities:
      - name: Invoice               # singular; gets Create, Update, Delete, GetById, paged GetAll
        fields:
          - CustomerId: Guid        # shorthand
          - "Reference:string"      # shorthand, CLI style
          - name: AmountCents       # long form, needed for rules
            type: long
            rules: [GreaterThan(0)]
          - DueDate: DateOnly?      # ? = optional
    commands:                       # bespoke only: CRUD comes from the entities
      - name: VoidInvoice
        kind: update                # create (POST) | update (PUT, gets {id}) | delete (DELETE, no fields) | action (POST, stores nothing)
        fields: [Reason: string]
        returns: Invoice                 # optional: an entity or a list of fields; the Id when left out
        route: /api/invoices/{id}/void   # optional; inferred when left out
    queries:
      - name: SearchInvoices
        params: [CustomerId: Guid]
        returns: Invoice                 # an entity, or a list of fields:  returns: [Number: string, Total: decimal]
        paged: true                      # or  collection: true  for a plain list; leave out for one item
        route: /api/invoices/search      # optional
```

Only `solution` is required. Every option has a default (the first value listed above). Unknown
keys are errors, so typos never pass silently.

### Options

| Key | Values (default first) | Fixed after creation? |
|---|---|---|
| `solution` | a C# name | yes |
| `adapter` | `mediator`, `wolverine` | yes |
| `persistence` | `in-memory`, `none`, `efcore-postgres`, `efcore-sqlserver`, `marten` | yes |
| `architecture` | `clean-architecture`, `vertical-slice` | yes |
| `apiStyle` | `minimal-api`, `controllers` | yes |
| `framework` | `net10.0`, `net11.0` (the SDK must be installed) | yes |
| `solutionFormat` | `slnx`, `sln` | yes |
| `database.applyMode` | `manual`, `on-generate`, `on-startup` | no |

- **adapter**: `mediator` uses the MIT-licensed Mediator library (`ISender`); `wolverine` uses the
  Wolverine message bus. Both produce the same HTTP surface.
- **persistence**: `in-memory` needs no database (good for trying things); `efcore-postgres` and
  `efcore-sqlserver` use EF Core; `marten` stores documents in PostgreSQL; `none` generates
  handlers without storage.
- **architecture**: `clean-architecture` makes Api, Application, Domain and Infrastructure
  projects; `vertical-slice` makes one Api project with a folder per feature.
- **database.applyMode**: only the solution's runnable `src/<Solution>.Migrations` project changes the
  schema; the AppHost and `docker compose` run it before the API, and the API stops at startup if the
  database is behind. `on-generate` also runs it after each `apply` (best effort); `manual` and
  `on-startup` don't. (In solutions made before that project, `on-startup` makes the app apply changes.)
- **After an entity change** with EF Core, `apply` adds the migration itself and names it in its output.
  Read it before running it, above all when `apply` says it drops or may lose data (`migration.losesData`). Adding the
  migration builds the solution; if your code doesn't compile, `apply` warns `migration-not-added`, and the next
  `apply` adds it once the build is fixed. With Marten, extra SQL
  (views, functions, indexes) goes in `src/<Solution>.Migrations/Scripts`, run by grate.

### Modules and multi-file specs

A feature can belong to a **module** (bounded context) with `module: Billing`. Its features are
grouped under `Features/Billing/` and its routes under `/api/v1/billing/...`. All tables are in the database's
default schema (`public`). Entity and feature names stay unique across the whole solution.

**Write one file per feature**, whatever the size of the spec: settings in `solution.yaml`, each feature in
`features/<feature>.yaml`, or `features/<module>/<feature>.yaml` when it has a module. Small files are easy to
review and don't cause merge conflicts. (`features:` inline in one file also works; the short examples in this
guide use it. Keep that for throwaway specs, or when the person asks for a single file.)

`include:` lists files or folders inside the spec's own folder (a folder
means every `*.yaml`/`*.yml` beneath it); each included file is one feature, with the same keys as an
entry under `features:`:

```text
solution.yaml                    solution: BillingService
                                 include: [features]
features/billing/invoices.yaml   module: Billing
                                 name: Invoices
                                 entities: ...
features/billing/customers.yaml  module: Billing
                                 name: Customers
                                 entities: ...
```

`validate` also takes one feature file on its own. Write the feature files first and `solution.yaml` last, because
an `include:` that points at nothing is an error; then validate `solution.yaml`, which checks them together.

### Features, entities, fields

- A **feature** groups entities, commands and queries. Its first entity's routes are
  `/api/v1/<feature-in-kebab-case>`; later entities nest: `/api/v1/invoices/line-items`.
- **Versioning:** every route starts with `/api/v1`. Set `apiVersion: 2` for another, or `none` to leave
  it out. A `route:` under `/api` gets the version too, so write it without one; write
  `/api/v2/...` to serve one operation under another version. An existing solution without a version
  keeps its routes until its spec sets `apiVersion`; changing it moves every route, so tell the person.
- An entity's `behaviours` pick the interfaces it implements: `audit` (created/updated at and by),
  `correlation` (the request that last wrote the row) and `softDelete` (DELETE marks the row, reads leave
  it out). Default: `[audit, correlation]`. Their fields are added and filled in for you; don't list them.
- An **entity** gets an `Id` (Guid) automatically and full CRUD: `POST /api/v1/invoices`,
  `GET /api/v1/invoices/{id}`, `GET /api/v1/invoices?page=1&pageSize=20`, `PUT /api/v1/invoices/{id}`,
  `DELETE /api/v1/invoices/{id}`.
- A **field** is `Name: Type`, `"Name:Type"` or `{ name, type, rules }`. Types are C# types:
  `string`, `int`, `long`, `decimal`, `double`, `bool`, `Guid`, `DateTime`, `DateTimeOffset`,
  `DateOnly`, `TimeOnly`, `TimeSpan`, and `?` for optional.
- An entity's field can also be `readOnly: true`: only your command handlers set it (see
  *A state-changing command* below).
- `type: enum` (or `enum?`) with `values` is a fixed set: `{ name: Status, type: enum, values: [Available,
  Rented, Retired] }`. It generates the C# enum `<Entity><Field>` (`MachineStatus`), stored and sent as text; an
  unknown value answers 400. Use that name as the type of other fields, `params` and `returns`:
  `params: [Status: MachineStatus?]`. Handlers can use the enum as is.
- `default` (string, bool, number or enum) is used when a create or bespoke request leaves the field out:
  `{ name: Currency, type: string, default: USD }`. A `readOnly` field starts with it. The CRUD Update must
  still send the field (400 otherwise), because PUT replaces the whole row.
- `index: true` on an entity's field: the database gets a plain (non-unique) index, for a field you search or sort by,
  such as a date or a status (`{ name: BookedFor, type: DateTimeOffset, index: true }`). EF Core and Marten.
- `renamedFrom: <old name>` renames a field and keeps its data: `{ name: MobileNumber, type: string, renamedFrom: Phone }`.
  `apply` needs no `--allow-removals`, reports `renamed: field Customers.Customer.Phone -> MobileNumber`, and the EF Core
  migration renames the column instead of dropping it. Keep the type and default the same for the rename (change them in
  a later `apply`). Leaving `renamedFrom` in the spec afterwards is harmless. Your own code in regions that uses the old
  name needs the new one. With Marten, documents already stored keep the value under the old name.
- `renamedFrom: <old name>` on an **entity** renames it and keeps its rows: `- name: Client` with `renamedFrom: Customer`.
  Rename it within its feature (the feature's name and routes stay), and write `references:` and `returns:` with the new
  name in the same `apply` (`validate` says so when one still names the old entity). `apply` needs no
  `--allow-removals`, reports `renamed: entity Customers.Customer -> Client`, and the EF Core migration
  (`Rename<Old>To<New>`) renames the table, its primary key, indexes and the foreign keys to it instead of dropping
  it. Its classes, operations and files get the new name (`CreateClient`); hand-written code in their regions moves to
  the new files with the entity's name changed in it (`files.moved`; a copy of each old file is kept in
  `.architect/removed/`), and `apply` lists those regions to review. Your code elsewhere that names the old classes
  needs the new names. Leaving `renamedFrom` afterwards is harmless. With Marten, documents stay in the old entity's
  table (`mt_doc_customer`) and the renamed one starts empty: copy them over yourself if you need them.
- `unique: true` on an entity's field: no two rows may have the same value (`{ name: SerialNumber,
  type: string, unique: true }`). Create and Update answer 409 for a duplicate, and EF Core and Marten get a
  unique index. Empty values and soft-deleted rows don't count.
- **rules** are FluentValidation expressions: `NotEmpty()`, `GreaterThan(0)`,
  `MaximumLength(200)`, `EmailAddress()`, `Matches("^[A-Z]{3}$")`. On a string field of an entity, `MaximumLength(n)`
  (or `Length(min, n)`) also sizes its EF Core column: `varchar(n)` on PostgreSQL, `nvarchar(n)` on SQL Server. Quote a rule with a comma inside
  `[ ]`: `rules: ["InclusiveBetween(1, 10)"]`. Sensible defaults are added for you (for example
  `NotEmpty()` on required strings, Guids and dates). They work on command fields and query `params` too, and
  can compare two of them: `{ name: EndDate, type: DateOnly, rules: [GreaterThan(x => x.StartDate)] }`.

### Commands and queries

Write only the operations CRUD doesn't cover.

- **commands**: `kind` is `create` (POST, 201), `update` (PUT, an `Id` is added), `delete` (DELETE,
  takes no fields) or `action`: a POST that stores nothing, such as a price quote. It answers 200 with its
  `returns`, which it must have, and no `Location`. Without `route`, a bespoke command in a feature that has entities gets
  `/api/v1/<feature>/{id}/<command-in-kebab-case>` (update/delete) or `/api/v1/<feature>/<command>`.
  `returns` and `collection` work as for a query; without `returns` a command returns the `Id`. A create's
  result needs an `Id` (its `Location` is made from it), and a delete takes no `returns`.
- **queries**: always GET. `params` are bound from the query string, or from the route when the
  only parameter ends in `Id`. `returns` is an entity's name (its Id and fields) or a list of fields;
  `collection: true` makes it a list, `paged: true` a page of one (adds `page` and `pageSize`, like
  `GetAll`).
- Two operations on the same method and route are rejected (`model-invalid`); give one a `route`.

## What you get, and what is yours to write

- **Works out of the box:** every entity's CRUD (create, get by id, paged list, update, delete)
  with validation (run in the dispatcher pipeline), persistence, endpoints, the standard success
  envelope and RFC 7807 Problem Details for every error. `apiStyle: controllers` gives one
  `[ApiController]` per route group: `/api/v1/<feature>`, and one for each later entity.
- **Stubs to fill in:** every bespoke command and query. Its handler body is a protected region
  that throws `NotImplementedException` (the endpoint answers 500) until you write it. `validate`,
  `plan` and `apply` list them as `handlersToWrite`. The stub already opens storage: keep that first
  line and use `session` (Marten), `dbContext` (EF Core) or `store` (in-memory). Marten sessions don't
  track changes, so call `session.Store(entity)` before `SaveChangesAsync`.
- **Services in a bespoke handler:** add them in its `services` region, which survives `apply` too: a
  parameter such as `IEmailSender email,` (Wolverine), or a field and constructor parameter
  (Mediator). For an extra namespace, add a `global using` to a file of your own in that project.
- **Results:** say what a bespoke query or command returns with `returns`; only its handler body is then left
  to write. Without it a query repeats its parameters and a command returns the `Id`.
- **Build an entity's result with `From` and `Projection`.** When the result is an entity (`returns: Vehicle`, and every
  GetById and GetAll), its record has `XResult.From(entity)` and `XResult.Projection`, which the generator keeps in step
  with the entity. Use them instead of `new XResult(entity.Id, entity.Make, ...)`, so your handler keeps compiling when
  fields are added or removed: `return Result<StartJobResult>.Success(StartJobResult.From(job));`, and in a query
  `.Select(ListJobsForVehicleResult.Projection).ToListAsync(cancellationToken)`.
- **Indexes and constraints of your own** (EF Core): write them in the `configuration` region of
  `Configurations/<Entity>Configuration.cs`, then add a migration. A request that breaks a unique, foreign
  key, check or exclusion constraint answers 409, with every database. (A solution created by an older
  version answers 500; `docs/guide/troubleshooting.md` has the change for its exception handler.)
- **Links between entities:** a `Guid` field named `<Entity>Id` with `references`, for example
  `{ name: CustomerId, type: Guid, references: Customer }`. Create and Update answer 400 when that
  customer doesn't exist (or is soft-deleted), and deleting a row that others still use answers 409.
  EF Core also gets a foreign key. An empty optional link isn't checked, and without `references`
  nothing is. There are no navigation properties.
- **No double bookings:** `noOverlap: { from: StartsAt, to: EndsAt, per: MachineId }` on an entity keeps two rows'
  periods apart (DateOnly, DateTime or DateTimeOffset; an optional `to` means no end). Create and Update answer 409
  naming the row in the way, and 400 when `to` is before `from`; soft-deleted rows don't count. Add
  `endTaken: true` for whole days, where a rental until the 5th takes the 5th. It holds under load with every
  provider: EF Core on PostgreSQL gets an exclusion constraint in its migration, the others a lock. Don't write
  this check or constraint by hand.
- **Lists filter by their links.** Every `references` field is also an optional filter on the entity's list:
  `GET /api/v1/vehicles?customerId=<id>` lists one customer's vehicles, with paging and the total count of
  what matches; several filters combine (`?customerId=...&mechanicId=...`). So don't write a "list X for Y"
  query; write one only for another order, shape or filter.
- **A state-changing command** (cancel, approve, void): add the nullable fields it sets to the
  entity and set them in the command's handler. Mark them `readOnly`, so that they are stored and
  returned but an ordinary Create or Update can't change them:
  `{ name: CancelledAt, type: "DateTimeOffset?", readOnly: true }`.
- **Tests:** a new solution's test projects hold smoke tests (the app starts, health checks
  answer). Passing tests mean it builds and runs, not that business logic is covered.
- **Routes:** inferred routes for bespoke operations are `/api/v1/<feature>/<operation>`; give a
  `route` for a REST-style one, such as `route: /api/appointments/by-practitioner/{practitionerId}`.

## Working in a generated solution

- **Protected regions** (`// <architect:region name="...">` … `// </architect:region>`) hold
  hand-written code, such as handler bodies and EF Core constraints. They survive every `apply`/`generate`. Everything
  else in a generated file is overwritten. `plan` lists the files whose edits would go
  (`files.overwrittenEdits`), and `apply` first copies each one to `.architect/overwritten/`. Files the generator doesn't list in
  `.architect/manifest.json` (such as `Program.cs`) are written once and are yours.
- **Don't edit** `.architect/model.yaml` (rebuilt from the spec by `apply`) or
  `.architect/manifest.json`.
- Every new solution has its own `AGENTS.md` and `CLAUDE.md` with these rules.
- An existing solution built step by step can switch to the spec workflow with
  `architect-luna spec export` (writes `architect.yaml` in the solution root).

## Packs: change what is generated

A pack is a folder with `pack.yaml` and Scriban templates. It can replace a built-in template by
id, fill a hook inside one (whole lines inserted at that spot) and add files once per solution,
feature, entity, command or query. Packs hold templates and settings only; nothing in them runs.
List them in the spec, in layer order (later packs win):

```yaml
packs:
  - source: ../packs/house-rules            # a folder, relative to the spec: read fresh every apply
  - source: https://example.com/acme-saga-1.2.0.zip   # a zipped pack, downloaded once and cached
    sha256: 0f355aee...                     # optional: the download must have this SHA-256
    options: { auditLog: false }            # values for the pack's options
  - source: git+https://github.com/acme/packs.git     # a git repository (also git+ssh://)
    ref: v1.4.0                             # tag, branch or commit; the lock records the commit
    path: packs/saga                        # the pack's folder in the repository
  - source: nuget:Acme.Packs.Audit          # a NuGet package on any feed
    version: 2.*                            # exact or a range; the lock records the exact version
    feed: acme                              # an address, a nuget.config source name or a folder (default nuget.org)
  - source: s3://acme-packs/house-rules-1.0.0.zip                  # Amazon S3 (or S3-compatible)
  - source: azblob://acmepacks/packs/house-rules-1.0.0.zip         # Azure Blob Storage: account/container/blob
```

Sign-in never goes in the spec: git uses your git sign-in; NuGet uses nuget.config credentials or a
credential provider; S3 and Azure use their default credential chains (environment, profile,
managed identity, `az login`); an https server gets `ARCHITECT_LUNA_PACK_TOKEN_<HOST>`. Every
remote pack is pinned in the lock (commit, version, SHA-256) and cached, so later runs repeat
exactly and work offline; `packs update` moves the pins on purpose.

- `apply` and `plan` say which pack is new, changed or removed since `.architect/packs.lock`, and
  which files each one shapes. `apply` rewrites the lock; `apply --locked` (CI) stops instead.
- `packs list` shows each pack and what it changes; `packs update [id]` accepts changes on purpose;
  `packs pack <folder>` writes `<id>-<version>.zip` (or `--format nupkg` for a NuGet feed) and its
  SHA-256 for sharing.
- Built-in template ids: `mediator/handler`, `mediator/message`, `wolverine/handler`,
  `wolverine/message`, `shared/validator`, `shared/command-endpoint`, `shared/query-endpoint`,
  `shared/feature-controller`, `shared/record`, `shared/mappings`, `shared/pack-registrations`.
  Hooks: `handler.usings`, `handler.members`, `handler.before-body`, `handler.services`,
  `validator.rules`, `endpoint.metadata`, `controller.attributes`, `mappings.members`,
  `registrations.usings`, `registrations.services`, `registrations.app`.
- **Pack keys**: a pack can add spec keys, written `<pack id>/<name>` on the solution, a feature, an
  entity, a command or a query, such as `luna-chain/chain: [CheckCreditLimit, CheckFraudScore]` on a
  command. `validate` checks each against the pack's schema (with the line and a "did you mean"); the
  pack's README lists its keys. Write only keys of packs the spec lists.
- `packs check <folder> --spec <fixture>` builds and tests a pack before publishing it;
  `--previous <published version>` refuses a version number too low for the change.
- Example packs in the ArchitectLuna repository (`packs/`): luna-chain (chain of responsibility),
  luna-saga, luna-messaging (outbox and inbox), luna-auth, luna-resilience, luna-audit, luna-mapster.
- A template that fails stops `apply` before anything is written. Authoring guide: `docs/packs.md`.

## Guardrails

- **Removals** (a feature, entity, field, command or query that left the spec) are refused with
  exit code 2 until you pass `--allow-removals`. Then generated files no longer produced are
  deleted; hand-edited ones are first copied to `.architect/removed/`. Agents: only pass it when
  the person asked for the removal, and show them `plan --allow-removals` first.
- **Files that aren't needed any more** though nothing was removed, such as the validator of a query that
  lost its last rule, are deleted without the flag if nobody edited them. An edited one stays, still
  works, and is listed in `files.leftovers`: check whether it should go.
- **Fixed settings** (`solution`, `adapter`, `persistence`, `architecture`, `apiStyle`,
  `framework`, `solutionFormat`) can't change on an existing solution; `apply` refuses (exit 2).
  Changing one means a new solution.
- **Renames**: a field or entity renamed with `renamedFrom` keeps its column or table and data. Any other rename (a
  feature, command or query) is a removal plus an addition. Hand-written region code moves only by hand (it is
  in `.architect/removed/` after an `--allow-removals` apply).
- **Stale regions**: when `apply` warns that the generator's code for a region you edited has
  changed, merge that region by hand.
- Nothing prompts when input or output isn't a terminal, so `apply` never hangs in scripts.

## Verifying the output

```bash
dotnet build <solution folder>
dotnet test <solution folder>                       # the generated test project
dotnet run --project <solution>/src/<Solution>.AppHost  # database + API + Aspire dashboard (Docker for a database)
dotnet run --project <solution>/src/<Solution>.Api      # API alone: Swagger UI at /swagger (Development), health at /health
```

Every solution's own `README.md` lists its projects, what each is for, and how to run it.
Ports come from the solution's name, so several solutions can run at once; the `README.md` has them.

## Other commands

| Command | What it does |
|---|---|
| `spec init [path]` | Commented starter spec with an example feature in `features/`, plus the JSON Schema beside it (`--solution`, `--adapter`, `--persistence`, `--architecture`, `--api-style`). |
| `spec export [path]` | Spec from the current solution's model. |
| `schema [--output file]` | Print or write the JSON Schema. |
| `new api <Name>` | Scaffold an empty solution (step-by-step workflow). |
| `add feature/entity/crud/command/query/field` | Change the model of the solution in the current folder. |
| `generate` | Render the model to code (with the packs the model lists). |
| `packs list`, `packs update [id]`, `packs pack <folder>` | Packs in the solution, accept their changes, zip one (or make a NuGet package) to share. |
| `sync entity`, `update entity`, `config set` | Smaller model edits. |

Every command takes `--help` with examples. Editor autocomplete: keep the
`# yaml-language-server: $schema=...` line at the top of a spec and the schema file next to it
(`spec init` and `spec export` write both), with the YAML extension installed in VS Code.
