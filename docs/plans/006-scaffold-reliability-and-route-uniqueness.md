# Plan 006: Scaffold reliability, .sln/.slnx support, and route uniqueness

- **Status:** Done
- **Complexity:** L (touches `ArchitectLuna.Core` route inference, model validation, and protected-region merging; new CLI options)
- **Author:** Claude (review + fix session, 2026-12-22)
- **Date started:** 2026-12-22
- **Checklist used:** `docs/workflow/checklists/new-cli-command.md` (for the new `new api` options)

## Summary

A review of the tool on 2026-12-22 found four defects that stopped a freshly scaffolded project
from working out of the box. This plan fixes all four:

1. **`new api` failed outright.** Every `dotnet add package` was unpinned, so it resolved
   "latest". Once .NET 11 packages shipped, `Microsoft.AspNetCore.Mvc.Testing` 11.x (net11.0-only)
   failed restore on .NET 10 and `new api` exited non-zero. Unpinned versions also made scaffolds
   non-reproducible.
2. **Two entities in one feature crashed at runtime.** Routes were inferred from the feature name
   only, so `Invoice` and `LineItem` in feature `Invoices` both mapped `POST /api/invoices` etc.
   The solution compiled but every shared route threw `AmbiguousMatchException`.
3. **Auto-formatting never ran on .NET 10.** `dotnet format` was pointed at `{name}.sln`, but
   .NET 10's `dotnet new sln` creates `{name}.slnx`; the failure was swallowed as a warning. The
   generated Dockerfile had the same hardcoded `.sln` in its restore step, so `docker build`
   would fail too.
4. **`add field` silently skipped hand-edited handlers.** A handler body is one protected region;
   once edited it is (correctly) preserved, but the new field was then never mapped and nothing
   said so. Relatedly, region "pristine" detection hashed exact text, so a `dotnet format` pass
   (now that formatting actually runs) could have made every region look hand-edited.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `Naming/RouteInference`: entity-aware routes + `FindCollisions`; `Validation/ModelValidator`: route clashes are errors; `ProtectedRegions/ProtectedRegionMerger`: `StaleRegions`, whitespace-insensitive hashes (legacy exact hashes still accepted); `Generation/FileWriter.Write` returns stale region names. |
| `ArchitectLuna.Templates` (`.sbn` files) | Unaffected. |
| `ArchitectLuna.Adapters.MediatR` / `.Wolverine` | Unaffected (both consume `RouteInference`, so parity is automatic). |
| `ArchitectLuna.Persistence.*` | Unaffected (package lists unchanged; versions now come from the CLI catalog). |
| `ArchitectLuna.Cli` | New `Scaffolding/TargetFrameworks` (per-framework pinned package catalog, SDK check) and `Scaffolding/SolutionFiles` (find `.slnx`/`.sln`); `new api --framework` and `--solution-format`; every package add pinned; Dockerfile/Directory.Build.props take the framework and real solution file; `GenerationRunner` prints stale-region warnings. |
| `ArchitectLuna.Ui` | Unaffected (generates via the CLI). |
| Tests | Core: `Routing/MultiEntityRouteTests`, new `ProtectedRegionMergerTests` cases. Template: `Scaffolding/TargetFrameworkAndSolutionFormatTests`, `VerticalSlice/MultiEntityRouteSnapshotTests`. E2E: `AutoFormattingTests.NewApi_EitherSolutionFormat_IsFormattedAndBuilds`. |
| Docs / CI | README, ROADMAP, this plan. CI still runs .NET 10 only (see Outcome). |

## Design decisions

- **Pin per target framework in the CLI, not in adapters.** Adapters/providers keep declaring
  package *names* (Core stays version-agnostic); `TargetFrameworks` maps name → version per
  framework. An unpinned name throws, and a Template test proves every adapter/provider/test
  package is pinned for every supported framework. Rejected: `Directory.Packages.props` central
  package management in generated solutions — bigger change to generated output for the same win.
- **.NET 10 is the floor and default; .NET 11 is opt-in via `--framework net11.0`.** Framework-
  coupled packages (EF Core, Npgsql, Microsoft.Extensions.*, Mvc.Testing, Serilog.AspNetCore) use
  the matching major line. `new api` checks `dotnet --list-sdks` first and fails with a clear
  message instead of half-scaffolding. Adding .NET 12 later is one catalog entry.
- **`--solution-format slnx|sln`, default `slnx`.** Everything that names the solution file goes
  through `SolutionFiles.Find`, which accepts either.
- **Route rule: first entity keeps the feature route, later entities nest.** `LineItem` in
  `Invoices` becomes `/api/invoices/line-items[/{id}]`. Rejected: always using the entity plural
  (`/api/invoices` vs `/api/billing/invoices`) — it would silently change every existing single-
  entity API whose entity name differs from its feature. Adding a second entity never changes the
  first entity's routes. Hand-authored commands/queries in a feature that has entities get their
  name in the route (`PUT /api/invoices/{id}/void-invoice`) so they can't shadow CRUD; features
  with no entities keep the old plain route. Anything that still clashes (e.g. two explicit
  routes) is a model validation error at `generate`, never a runtime crash.
- **Stale-region warnings, not merges.** When a hand-edited region is kept but the generator's
  own output for it changed since the edit, `generate`/`add field`/`sync entity` list it as a
  warning, once per change (the stored hash then advances to the new generator output). Rejected:
  three-way merging into user code — too risky for a generator to do unasked.

## Invariant check

- [x] Adapter parity preserved — routes come from shared `RouteInference`; snapshot test runs both adapters.
- [x] Core stays framework-free — no new package references; Core returns stale names, the CLI prints them.
- [x] Adapters do no file I/O — unchanged.
- [x] Protected regions survive regeneration — strengthened (format-insensitive), tests added.
- [x] `HandlerBinding` single-dependency cap respected — untouched.
- [x] Template gotchas — no template changes.

## Steps

1. **Pinned packages + framework option** — `TargetFrameworks.cs`, `SolutionScaffolder`, `TestProjectScaffolder`, `ProjectFiles`, `NewApiCommand` — verify: Template pin-coverage test; `new api` exits 0 and every PackageReference carries the catalog version.
2. **.sln/.slnx** — `SolutionFiles.cs`, `SolutionScaffolder.TryRunDotnetFormat`, `InfrastructureFiles.Dockerfile` — verify: `new api --solution-format sln|slnx` formats with no warning and builds (E2E).
3. **Routes** — `RouteInference`, `ModelValidator` — verify: Core route tests; generated two-entity API serves both entities.
4. **Stale regions** — `ProtectedRegionMerger`, `FileWriter`, `GenerationRunner` — verify: Core merger tests; `add field` after editing one handler warns for that handler only and updates the rest.

## Test plan

- Core.Tests: `MultiEntityRouteTests` (7), four new `ProtectedRegionMergerTests` cases.
- Template.Tests: `TargetFrameworkAndSolutionFormatTests`, `MultiEntityRouteSnapshotTests` (both adapters).
- E2E: `NewApi_EitherSolutionFormat_IsFormattedAndBuilds` (sln + slnx); the existing adapter ×
  persistence × layout matrix covers pinned versions for every provider.

## Outcome

Shipped as planned. Verified locally on the .NET 10.0.116 SDK:

- Solution builds; Core.Tests 93/93 and Template.Tests 189/189 pass.
- Manual runs: default `new api` (clean architecture, `.slnx`) now exits 0 with every package
  pinned; with `Invoice` + `LineItem` in one feature plus a bespoke `VoidInvoice`, `generate`
  formatted the code, the solution built, its own tests passed, and the API served CRUD on both
  `/api/invoices` and `/api/invoices/line-items` (the old build crashed on these with
  AmbiguousMatchException). Editing `CreateInvoiceHandler` then `add field DueDate` kept the edit,
  updated every other handler, and printed one warning naming that handler; a second `generate`
  printed none. `new api --solution-format sln --adapter wolverine --persistence efcore-postgres
  --architecture vertical-slice` with two entities also built.
- `--framework net11.0` could not be built here (no .NET 11 SDK in the sandbox); `new api` correctly
  refuses it with a clear message when the SDK is missing. The net11.0 pins were chosen from each
  package's published target frameworks. CI should add a .NET 11 cell to confirm.

Found during E2E verification and fixed here: with formatting finally running, `dotnet format`
hung indefinitely when the CLI itself was started by another process that holds its stdin open
(the E2E test host did; a CI runner or IDE task could too). `SolutionScaffolder.RunDotnet` now
closes the child's stdin, drains stdout/stderr concurrently (sequential `ReadToEnd` could
deadlock on a full pipe), and `dotnet format` runs under a 3-minute cap that kills the process
tree and logs a warning instead of hanging.

Found by GitHub CI and fixed here: newer .NET 10 SDKs (10.0.4xx; the sandbox had 10.0.1xx)
default `dotnet sln add --include-references` to true, so adding a test project also tried to add
the Api project it references and failed with "Solution folder 'src' already contains a project
with the filename ...", breaking every `new api`. All `sln add` calls now go through
`SolutionScaffolder.AddToSolution` with `--include-references false` (every project is
registered explicitly anyway). The CLI's dotnet calls and the E2E `ProcessRunner` also set
`MSBUILDDISABLENODEREUSE=1`: a reusable MSBuild node inherits the redirected output pipes and
kept them open for ~15 minutes after a build, which stalled the E2E suite between tests.

Also found by CI: Marten 10.6 pulls Microsoft.Extensions.Logging.Abstractions 11.x, so the
net10.0 pin of Microsoft.Extensions.DependencyInjection/Configuration.Abstractions moved to 11.0.1
(both ship a net10.0 build) to avoid an NU1605 downgrade in Clean Architecture's Infrastructure.

Final verification (2026-12-22): Core.Tests 93/93, Template.Tests 189/189; the full E2E suite ran
locally on SDK 10.0.116 with 36/37 passing, the one failure being Wolverine + Marten Clean
Architecture on the build from before the abstractions fix, which then passed on rerun. GitHub
CI on SDK 10.0.405 passed fast tests and all 20 adapter × persistence × layout smoke cells; its
E2E job was cancelled when GitHub Actions were paused (manual-only) at Martin's request.

Paging fix (added at Martin's request after the review): a generated `GET` list endpoint called
without `page`/`pageSize` returned 500 ("Required parameter int PageSize was not provided"),
although the README says both default to 1/20. The paged query record now declares
`int Page = 1, int PageSize = 20` (new optional `MessageFieldRenderModel.DefaultValue`, rendered
by both adapters' Message templates), which minimal-API `[AsParameters]` and controller
`[FromQuery]` binding both honour. The handler-side clamp (page >= 1, pageSize capped at 100) is
unchanged. Verified with Template tests for both adapters and by calling `GET /api/invoices`
with no paging parameters on a MediatR minimal-API and a Wolverine controllers solution (200,
page 1, pageSize 20).
