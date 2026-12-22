# Plan 007: One spec file in, whole solution out (`apply`)

- **Status:** Done
- **Complexity:** L (new CLI verbs `apply` and `spec export`; new Core spec layer; generation pipeline gains pruning)
- **Author:** Claude (Sprint 1 session, 2026-12-22)
- **Date started:** 2026-12-22
- **Checklist used:** `docs/workflow/checklists/new-cli-command.md`
- **BMAD:** Epic 1, Sprint 1 — requirements `_bmad-output/planning-artifacts/prd.md`, stories and
  sprint status in `_bmad-output/implementation-artifacts/`

## Summary

Today a solution is built from a chain of commands (`new api`, `add feature`, `add entity`,
`add command`, `add query`, `generate`), and its shape exists only in that history and in
`.architect/model.yaml` (an internal file full of synthesized CRUD). After this change a single
YAML **spec file** describes the whole solution — scaffold options plus features, entities,
fields, rules and bespoke commands/queries — and `architect-luna apply <spec>` scaffolds,
models and generates it in one deterministic run. Re-running `apply` after editing the spec
brings the solution up to date, keeps hand-edited protected regions, refuses settings that can't
change after scaffolding, and only removes generated code when asked (`--allow-removals`), backing
up any hand-edited file first. `spec export` writes a spec from an existing model so projects built
the old way can switch.

## Spec format

```yaml
solution: BillingService            # required; also the root namespace
adapter: mediatr                    # mediatr | wolverine                         (default mediatr)
persistence: in-memory              # none | in-memory | efcore-postgres | efcore-sqlserver | marten (default in-memory)
architecture: clean-architecture    # clean-architecture | vertical-slice          (default clean-architecture)
apiStyle: minimal-api               # minimal-api | controllers                    (default minimal-api)
framework: net10.0                  # net10.0 | net11.0                            (default net10.0)
solutionFormat: slnx                # slnx | sln                                   (default slnx)
database:
  applyMode: manual                 # manual | on-generate | on-startup            (default manual)

features:
  - name: Invoices
    entities:
      - name: Invoice
        fields:
          - CustomerId: Guid                 # shorthand
          - name: AmountCents                # long form, needed for rules
            type: long
            rules: [GreaterThan(0)]
      - name: LineItem
        fields:
          - "Description:string"             # CLI-style string also accepted
    commands:                                # bespoke only; CRUD comes from entities
      - name: VoidInvoice
        kind: update                         # create | update | delete (default create)
        fields: [Reason: string]
        route: /api/invoices/{id}/void       # optional
    queries:
      - name: SearchInvoices
        params: [CustomerId: Guid]
        route: /api/invoices/search          # optional
```

Defaults match `new api`'s, so a minimal spec is `solution:` plus `features:`. The options mirror
`new api` flags in camelCase so nothing new has to be learned.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | New `Spec/`: `SolutionSpec` (records), `SpecLoader` (YAML → spec, line-aware errors), `SpecModelBuilder` (spec → `ArchitectModel` via `ModelEditor`), `SpecDiff` (old vs new model: added/removed elements), `SpecExporter` + `SpecWriter` (model → spec → YAML). `Editing/ModelEditor`: optional `route` on `AddCommand`/`AddQuery`. `ProtectedRegions/ProtectedRegionMerger.EditedRegions`. New `Manifest/ManifestPruner`. No change under `Core/Generation/` and no model-schema change. |
| `ArchitectLuna.Templates` | Unaffected. |
| `ArchitectLuna.Adapters.MediatR` / `.Wolverine` | Unaffected (the spec produces the same model the `add` commands do). |
| `ArchitectLuna.Persistence.*` | Unaffected. |
| `ArchitectLuna.Cli` | New `Commands/ApplyCommand`, `Commands/SpecExportCommand`, `Scaffolding/SpecApplier` (root resolution, scaffold-setting checks, orchestration). `GenerationRunner.Run` gains options (prune) and reports written files. `Program.cs` registers `apply` and `spec export`. |
| `ArchitectLuna.Ui` | Unaffected; gap recorded in ROADMAP. |
| Tests | Core: `Spec/SpecLoaderTests`, `Spec/SpecModelBuilderTests`, `Spec/SpecDiffTests`, `Spec/SpecExportTests`, `Manifest/ManifestPrunerTests`. E2E: `SpecApplyTests` (two sample specs: apply, build, re-apply changed spec, build; removals; hand-edit survival; invalid spec writes nothing). |
| Docs / CI | README section, ARCHITECTURE component map, ROADMAP, this plan, `samples/`. CI runs the new E2E tests through the existing E2E job (no new axis). |

## Design decisions

- **A separate spec format, not "hand-write model.yaml".** `model.yaml` stays the internal Intent
  Model (CRUD expanded, entity links). The spec is the human-facing source; it is turned into the
  model by replaying `ModelEditor` operations onto an empty model, so CRUD synthesis, ordering and
  duplicate rules are exactly the `add` commands' rules (NFR1). Rejected: make `model.yaml` the
  spec — it would force people to write synthesized CRUD by hand or change the model schema.
- **Spec replaces the model's features wholesale on apply.** The desired model is built fresh
  from the spec every time, then compared with the current model only to report changes and guard
  removals. This keeps apply deterministic (same spec → same model, whatever the history).
- **YAML node walk instead of typed deserialization.** Lets the loader accept field shorthand,
  report every error at once with line numbers and paths, and reject unknown keys.
- **Scaffold-time settings are fixed after the first apply.** Adapter, persistence, architecture,
  API style, solution name, framework (read from `Directory.Build.props`) and solution format
  (read from the solution file) are compared and a mismatch is an error. `database.applyMode` may
  change (it already can, via `config set`). Rejected: silently ignoring a changed value (the
  spec would lie about the solution) or converting in place (that is the roadmap's
  `adapter switch`).
- **No `namespace` key.** Scaffolded foundation files use the solution name as namespace, so a
  different namespace would not compile; the spec doesn't offer what the tool can't do.
- **Removals are opt-in and never lose hand-written code.** Without `--allow-removals`, any
  removed feature/entity/field/command/query fails the run with a list. With it, files the
  manifest says were generated but this run didn't produce are deleted; if a file has a
  hand-edited region (region hash differs from the manifest, via new
  `ProtectedRegionMerger.EditedRegions`) it is first copied to `.architect/removed/<path>`.
  Their manifest entries and region hashes are removed. A removed field changes files rather than
  removing them, so it's covered by the existing stale-region warning.
- **Root resolution.** If the spec's folder contains `.architect/model.yaml`, that folder is the
  solution root; otherwise the root is `<--output or spec folder>/<solution>`, the same place
  `new api` would create it. An existing non-ArchitectLuna folder there is refused.
- **Formatting runs once, at the end** (scaffold runs without format, generation formats), so a
  first apply isn't formatted twice.
- **`spec export` omits CRUD-synthesized operations** (they have an `EntityName`) and writes
  fields in shorthand unless they have rules, so the exported file is what a person would write.
- **Validation before disk.** Spec errors, model-editor errors, `ModelValidator` errors and
  scaffold-setting conflicts all fail before any file is written.

## Invariant check

- [x] Adapter parity preserved — no adapter change; both receive the same model.
- [x] Core stays framework-free — the spec layer uses only YamlDotNet (already a Core dependency);
      adapter/provider names are validated as strings in Core (as `ModelValidator` already does)
      and resolved only in the CLI registries.
- [x] Adapters do no file I/O — unchanged; pruning is in `ManifestPruner`, called by the runner.
- [x] Protected regions survive regeneration — apply uses `FileWriter` unchanged; pruning backs up
      hand-edited files before deleting.
- [x] `HandlerBinding` single-dependency cap respected — untouched.
- [x] Template gotchas — no template change.

## Steps

1. **Story 1.1 Spec format and loader** — files: `Core/Spec/SolutionSpec.cs`, `Core/Spec/SpecLoader.cs` — verify: `SpecLoaderTests`.
2. **Story 1.2 Spec → model** — files: `Core/Spec/SpecModelBuilder.cs`, `Core/Editing/ModelEditor.cs` — verify: `SpecModelBuilderTests`.
3. **Story 1.3 `apply` for a new solution** — files: `Cli/Commands/ApplyCommand.cs`, `Cli/Scaffolding/SpecApplier.cs`, `Cli/Program.cs` — verify: manual apply + build, E2E.
4. **Story 1.4 Re-apply safely** — files: `Core/Spec/SpecDiff.cs`, `Core/Manifest/ManifestPruner.cs`, `Core/ProtectedRegions/ProtectedRegionMerger.cs`, `Cli/Scaffolding/GenerationRunner.cs`, `SpecApplier` — verify: `SpecDiffTests`, `ManifestPrunerTests`, E2E re-apply.
5. **Story 1.5 `spec export`** — files: `Core/Spec/SpecExporter.cs`, `Core/Spec/SpecWriter.cs`, `Cli/Commands/SpecExportCommand.cs` — verify: `SpecExportTests` round trip.
6. **Story 1.6 Samples, E2E, docs** — files: `samples/*.yaml`, `EndToEnd.Tests/SpecApplyTests.cs`, docs — verify: `dotnet test ArchitectLuna.sln`.

## Test plan

- Core unit tests listed above, including: shorthand/long-form fields, every error kind with line
  numbers, CRUD parity with `ModelEditor.AddEntity`, determinism (same spec twice → identical
  YAML), diff of added/removed elements, pruner backup of hand-edited files, export round trip.
- E2E (`SpecApplyTests`): sample 1 (MediatR, in-memory, Clean Architecture, minimal API, slnx)
  and sample 2 (Wolverine, EF Core Postgres, vertical slice, controllers, sln) are applied and
  built; a changed spec (new entity, new field) is re-applied over a hand-edited handler and
  built again with the edit intact; a removal is refused without the flag and pruned with it;
  an invalid spec writes nothing. These exercise two adapter × persistence × layout cells; the
  existing matrix tests still cover the rest (the spec reaches the same generators).

## Out of scope

- Changing adapter/persistence/architecture/framework of an existing solution.
- Identity-preserving renames (a rename is a removal plus an addition).
- UI support for specs.
- JSON schema for editor autocompletion (follow-up).

## Outcome (fill in at delivery)

- **Shipped** on branch `claude/project-thread-53o05h` (built on `claude/project-thread-bwt05f`):
  BMAD setup `07de9a8`; Stories 1.1–1.2 `cb897d2`; 1.3–1.4 `c82de92`; 1.5 `0ffafd9`; 1.6 and 1.7
  in the sprint-closing commit. Story-by-story record: `_bmad-output/implementation-artifacts/sprint-1.md`.
- **Deviation: Story 1.7 added mid-sprint.** MediatR was replaced by Mediator (MIT) at Martin's
  decision, because MediatR 13+ needs a commercial licence that generated projects would inherit.
  The adapter project, templates, registry, packages, docs and tests were renamed; `mediatr` stops
  with migration guidance rather than being mapped, because existing projects still reference the
  MediatR package. Samples and E2E tests run on Mediator.
- **Deviation: messages.** Pruning prints one summary line plus a line per backed-up file, not one
  line per deleted file (a removed entity deletes ~20 files).
- **Verification:** Core 117 tests and Template 197 tests green; `SpecApplyTests` (3 E2E tests)
  green: both samples applied and built, grown spec re-applied over a hand edit and built,
  feature removal refused then pruned with backup and built, export round trip, invalid /
  conflicting / retired inputs refused without writing. The billing sample was also run live
  (CRUD, paging and validation responses correct) and its generated test projects pass.
- **Not done:** the full E2E matrix wasn't re-run end to end for every Mediator cell (CI is paused);
  `--framework net11.0` remains unverified by a build.
- **Follow-ups** (in `docs/ROADMAP.md`): spec JSON schema, UI spec support, identity-preserving
  renames, automated MediatR → Mediator migration, YamlDotNet advisory bump.
