# Sample gallery

Twenty-one samples. This folder holds only what you would write: a spec (`solution.yaml`), or a short
script of commands (`recipe.sh`). The solutions the tool generates from them are in
[`generated-samples/<Solution>/`](../generated-samples/), produced by [`regenerate.sh`](regenerate.sh);
only `catalog` is committed, as an example; run the script for the rest. A test generates and builds
every sample, and checks that committed output still matches what the tool generates.

Read a spec, then open its solution to see what each line became. Run one:

```bash
architect-luna apply samples/clinic/solution.yaml --output ~/src
dotnet run --project ~/src/Clinic/src/Clinic.AppHost   # PostgreSQL (needs Docker), the API and the dashboard
```

PostgreSQL is the default in the samples. **Wolverine with PostgreSQL:** [commerce](commerce/), [catalog](catalog/) and
[helpdesk](helpdesk/). No Docker? [minimal](minimal/) and [wolverine-in-memory](wolverine-in-memory/) need no database.

## Start here

| Sample | What it shows |
|---|---|
| [minimal](minimal/) | the smallest useful spec; every option at its default |
| [fields-and-rules](fields-and-rules/) | every common field type, optional fields, all the ways to write validation rules |
| [custom-operations](custom-operations/) | bespoke commands of each kind, queries, explicit routes, a feature with no entity |

## Grouped features, one file each

| Sample | Modules | Adapter | Persistence | Layout | API style |
|---|---|---|---|---|---|
| [commerce](commerce/) | Catalog, Customers, Ordering, Billing, Shipping (11 features) | Wolverine (messages stored in the same database) | EF Core PostgreSQL | Clean Architecture | controllers |
| [clinic](clinic/) | Patients, Scheduling, Pharmacy, Billing (7 features) | Mediator | EF Core PostgreSQL | vertical slice | Minimal API |
| [logistics](logistics/) | Fleet, Dispatch, Warehousing | Wolverine (Marten integration) | Marten | Clean Architecture | Minimal API |
| [hr](hr/) | People, Leave, Payroll | Mediator | EF Core PostgreSQL | Clean Architecture | controllers |
| [events](events/) | Venues, Shows, Ticketing | Mediator | EF Core PostgreSQL | vertical slice | controllers |
| [helpdesk](helpdesk/) | Support, Knowledge | Wolverine (messages stored in the same database) | EF Core PostgreSQL | vertical slice | Minimal API |
| [billing](billing/) | Billing, Customers | Mediator | EF Core PostgreSQL | Clean Architecture | Minimal API |
| [catalog](catalog/) | Catalog | Wolverine (messages stored in the same database) | EF Core PostgreSQL | vertical slice | controllers |

How the multi-file layout works:

- `solution.yaml` holds the scaffold settings and an `include:` list. An entry is a file or a
  folder; a folder means every `*.yaml`/`*.yml` beneath it, sorted by path.
- Every included file is **one feature**: `module:`, `name:`, `entities:`,
  `commands:`, `queries:` — the same keys as an entry under `features:`.
- A feature with `module: Billing` is generated under `Features/Billing/{Feature}/` and its routes under
  `/api/v1/{module}/{feature}`. All tables are in the default schema (`public`).
- With `apiStyle: controllers` there is one controller per route group (`InvoicesController`
  holds exactly the `/api/v1/billing/invoices` endpoints), next to its feature's slices in
  `Features/{Feature}/`.

## Domain samples

| Sample | Domain | Stack |
|---|---|---|
| [clinic-booking](clinic-booking/) | patients, practitioners, appointments | Mediator, EF Core + PostgreSQL, Clean Architecture, minimal APIs |
| [fintech-ledger](fintech-ledger/) | accounts, journal entries, postings, transfers | Wolverine, Marten, Clean Architecture, controllers |
| [ecommerce](ecommerce/) | catalog, customers, orders | Mediator, EF Core + PostgreSQL, vertical slice, controllers, `.sln` |
| [auto-workshop](auto-workshop/) | customers, vehicles, service jobs, parts, mechanics, grown over six rounds (field and entity renames, removal, new links, narrowed types, column sizes, lists filtered by a link) | Mediator, EF Core + PostgreSQL, Clean Architecture, minimal APIs, **.NET 11** |
| [support-desk](support-desk/) | tickets, comments, agents | Mediator, Marten, vertical slice, minimal APIs |
| [equipment-rental](equipment-rental/) | items rented by the day, never twice on one day (`noOverlap`) | Wolverine, EF Core + PostgreSQL, Clean Architecture, minimal APIs |

## One option at a time

| Sample | What it shows |
|---|---|
| [no-persistence](no-persistence/) | `persistence: none`: every handler is yours to write |
| [wolverine-in-memory](wolverine-in-memory/) | Wolverine handlers with in-memory storage in Clean Architecture |
| [inventory-sqlserver](inventory-sqlserver/) | EF Core + SQL Server, controllers, `applyMode: on-generate` |

## Workflows

| Sample | What it shows |
|---|---|
| [flow-evolve-spec](flow-evolve-spec/) | one spec applied three times: grow, keep custom code, removals and backups, with the real output |
| [flow-cli-to-spec](flow-cli-to-spec/) | building with `new api` / `add ...` / `generate`, then `spec export` and `apply` |

## Which sample covers which option

The modular samples are covered by their own table above.

| Option | Values and the samples that use them |
|---|---|
| `adapter` | `mediator`: minimal, no-persistence, inventory-sqlserver, fields-and-rules, custom-operations, clinic-booking, ecommerce, support-desk, flow-evolve-spec · `wolverine`: wolverine-in-memory, fintech-ledger, flow-cli-to-spec |
| `persistence` | `in-memory`: minimal, wolverine-in-memory, flow-evolve-spec, flow-cli-to-spec · `none`: no-persistence · `efcore-postgres`: clinic-booking, ecommerce, fields-and-rules, custom-operations · `efcore-sqlserver`: inventory-sqlserver · `marten`: fintech-ledger, support-desk |
| `architecture` | `clean-architecture`: minimal, wolverine-in-memory, inventory-sqlserver, custom-operations, clinic-booking, fintech-ledger, flow-evolve-spec · `vertical-slice`: no-persistence, fields-and-rules, ecommerce, support-desk, flow-cli-to-spec |
| `apiStyle` | `minimal-api`: minimal, no-persistence, wolverine-in-memory, fields-and-rules, custom-operations, clinic-booking, support-desk, flow-evolve-spec · `controllers`: inventory-sqlserver, fintech-ledger, ecommerce, flow-cli-to-spec |
| `solutionFormat` | `slnx`: all but one · `sln`: ecommerce |
| `framework` | `net10.0` (default) in all. `net11.0` needs the .NET 11 SDK and has no sample yet |
| `database.applyMode` | `manual`: the in-memory and `none` samples (it has no effect there) · `on-startup`: clinic-booking, fields-and-rules, custom-operations, fintech-ledger, ecommerce, support-desk · `on-generate`: inventory-sqlserver |

## Regenerating and checking the samples

```bash
samples/regenerate.sh                  # rewrite every solution in generated-samples/
samples/regenerate.sh minimal clinic  # only some
samples/regenerate.sh --check --build  # regenerate into a temp folder, compare, build; exit 1 on any difference
samples/regenerate.sh --list           # sample names
```

The script builds the CLI from this checkout (or uses `ARCHITECTLUNA_CLI_PATH`), then for each
sample runs `recipe.sh` if there is one, or else `architect-luna apply solution.yaml`, in an empty
temp folder, and copies the resulting solution to `generated-samples/<Solution>/` without `bin/` and `obj/`. It needs bash, so
on Windows run it from Git Bash or WSL. A full run takes about five minutes with `--build --jobs 4`
on a 4-core machine (two samples at a time by default).

The `SampleGalleryTests` end-to-end tests run `regenerate.sh --check --build` for each sample, so
a change to the tool that changes generated code fails them until the samples are regenerated and
the new output committed. That's deliberate: the diff of the regenerated samples shows exactly how
the change affects real solutions.

**Adding a sample:** create `samples/<name>/solution.yaml` (or a `recipe.sh` that runs
`architect-luna` commands in the current folder), run `samples/regenerate.sh <name>`, and add the name to the tables above.

If a parallel run reports one sample's build failing with `ASPIRE009`, run that sample again on
its own (`samples/regenerate.sh --check --build <name>`): the Aspire build step occasionally trips
when several solutions build at once.

Classic `.sln` files get random project ids each time a solution is created. The script keeps the
committed `.sln` when only those ids differ, and `--check` ignores them.
