# Sample gallery

Fourteen samples, each a spec (or a short script of commands) plus the full solution
ArchitectLuna generated from it. Every generated file was written by the tool: the folders are
produced by [`regenerate.sh`](regenerate.sh), and a test checks they still match what the tool
generates and that every one builds.

Read a spec, then open the solution next to it to see what each line became. Every sample has a
README with what it shows, how to run it, which files to look at and its full list of routes.

## Start here

| Sample | What it shows |
|---|---|
| [minimal](minimal/) | the smallest useful spec; every option at its default |
| [billing](billing/) | two entities in one feature, bespoke command and query, rules |
| [fields-and-rules](fields-and-rules/) | every common field type, optional fields, all the ways to write validation rules |
| [custom-operations](custom-operations/) | bespoke commands of each kind, queries, explicit routes, a feature with no entity |

## Domain samples

| Sample | Domain | Stack |
|---|---|---|
| [clinic-booking](clinic-booking/) | patients, practitioners, appointments | Mediator, EF Core + PostgreSQL, Clean Architecture, minimal APIs |
| [fintech-ledger](fintech-ledger/) | accounts, journal entries, postings, transfers | Wolverine, Marten, Clean Architecture, controllers |
| [ecommerce](ecommerce/) | catalog, customers, orders | Mediator, EF Core + SQL Server, vertical slice, controllers, `.sln` |
| [support-desk](support-desk/) | tickets, comments, agents | Mediator, Marten, vertical slice, minimal APIs |

## One option at a time

| Sample | What it shows |
|---|---|
| [catalog](catalog/) | Wolverine, EF Core + PostgreSQL, vertical slice, controllers, `.sln`, schema on startup |
| [no-persistence](no-persistence/) | `persistence: none`: every handler is yours to write |
| [wolverine-in-memory](wolverine-in-memory/) | Wolverine handlers with in-memory storage in Clean Architecture |
| [inventory-sqlserver](inventory-sqlserver/) | EF Core + SQL Server, controllers, `applyMode: on-generate` |

## Workflows

| Sample | What it shows |
|---|---|
| [flow-evolve-spec](flow-evolve-spec/) | one spec applied three times: grow, keep custom code, removals and backups, with the real output |
| [flow-cli-to-spec](flow-cli-to-spec/) | building with `new api` / `add ...` / `generate`, then `spec export` and `apply` |

## Which sample covers which option

| Option | Values and the samples that use them |
|---|---|
| `adapter` | `mediator`: minimal, billing, no-persistence, inventory-sqlserver, fields-and-rules, custom-operations, clinic-booking, ecommerce, support-desk, flow-evolve-spec · `wolverine`: catalog, wolverine-in-memory, fintech-ledger, flow-cli-to-spec |
| `persistence` | `in-memory`: minimal, billing, wolverine-in-memory, fields-and-rules, custom-operations, flow-evolve-spec, flow-cli-to-spec · `none`: no-persistence · `efcore-postgres`: catalog, clinic-booking · `efcore-sqlserver`: inventory-sqlserver, ecommerce · `marten`: fintech-ledger, support-desk |
| `architecture` | `clean-architecture`: minimal, billing, wolverine-in-memory, inventory-sqlserver, custom-operations, clinic-booking, fintech-ledger, flow-evolve-spec · `vertical-slice`: catalog, no-persistence, fields-and-rules, ecommerce, support-desk, flow-cli-to-spec |
| `apiStyle` | `minimal-api`: minimal, billing, no-persistence, wolverine-in-memory, fields-and-rules, custom-operations, clinic-booking, support-desk, flow-evolve-spec · `controllers`: catalog, inventory-sqlserver, fintech-ledger, ecommerce, flow-cli-to-spec |
| `solutionFormat` | `slnx`: all but two · `sln`: catalog, ecommerce |
| `framework` | `net10.0` (default) in all. `net11.0` needs the .NET 11 SDK and has no sample yet |
| `database.applyMode` | `manual`: the in-memory and `none` samples (it has no effect there) · `on-startup`: catalog, clinic-booking, fintech-ledger, ecommerce, support-desk · `on-generate`: inventory-sqlserver |

## Regenerating and checking the samples

```bash
samples/regenerate.sh                  # regenerate every sample in place
samples/regenerate.sh minimal billing  # only some
samples/regenerate.sh --check --build  # regenerate into a temp folder, compare, build; exit 1 on any difference
samples/regenerate.sh --list           # sample names
```

The script builds the CLI from this checkout (or uses `ARCHITECTLUNA_CLI_PATH`), then for each
sample runs `recipe.sh` if there is one, or else `architect-luna apply <name>.yaml`, in an empty
temp folder, and copies the resulting solution back without `bin/` and `obj/`. It needs bash, so
on Windows run it from Git Bash or WSL. A full run takes about five minutes with `--build --jobs 4`
on a 4-core machine (two samples at a time by default).

The `SampleGalleryTests` end-to-end tests run `regenerate.sh --check --build` for each sample, so
a change to the tool that changes generated code fails them until the samples are regenerated and
the new output committed. That's deliberate: the diff of the regenerated samples shows exactly how
the change affects real solutions.

**Adding a sample:** create `samples/<name>/<name>.yaml` (or a `recipe.sh` that runs
`architect-luna` commands in the current folder), run `samples/regenerate.sh <name>`, write a
README like the others, and add the name to the tables above.

If a parallel run reports one sample's build failing with `ASPIRE009`, run that sample again on
its own (`samples/regenerate.sh --check --build <name>`): the Aspire build step occasionally trips
when several solutions build at once.

Classic `.sln` files get random project ids each time a solution is created. The script keeps the
committed `.sln` when only those ids differ, and `--check` ignores them.
