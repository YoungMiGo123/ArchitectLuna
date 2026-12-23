# Sprint 4: Finish evolving safely, and prove what is only built

- **Status:** done 2026-12-23. Started on Martin's word ("Start Sprint 4"); three tracks in parallel, each merged through its own pull request: A #29, B #30, C #32.
- **Goal:** close what Sprint 3 left open (lists filtered by a link, entity renames, column sizes),
  get the fast suites green on master, and run SQL Server for real.
- **Design:** `docs/plans/017-evolving-a-solution-safely.md` (gaps 6, 12, 13, 14); 9.3 and 8.1 each
  need their own plan in `docs/plans/` first (L).

## Tracks (one thread each, in parallel)

Each track owns its files; the track that finishes last updates this record and
`sprint-status.yaml`, and each track merges to master through its own pull request.

| Track | Stories | Touches |
|---|---|---|
| A: Lists and rules | 9.3 filter lists by a link; 8.1 no overlapping periods | route inference, adapters, providers, spec keys |
| B: Schema changes | 9.10 rename an entity; 9.11 column size from maximum length | EF Core migrations, `renamedFrom`, validation-to-column mapping |
| C: Test health and SQL Server | 9.13 plan-output tests; 9.12 faster smoke test; 10.1 SQL Server at runtime | tests, generated test host, SQL Server samples |

A and B both regenerate samples: merge one, then regenerate the other's samples on top before its merge.

## Sprint backlog

| Story | Title | Track | Status |
|---|---|---|---|
| 9.3 | Filter lists by a link | A | done |
| 8.1 | No overlapping periods (`noOverlap`) | A | done |
| 9.10 | Rename an entity and keep its table | B | done |
| 9.11 | Column size from maximum length | B | done |
| 9.13 | Fix the two plan-output tests | C | done |
| 9.12 | Faster smoke test | C | done |
| 10.1 | SQL Server at runtime | C | done |
| 9.14 | Rules without brackets (found by the demo) | C | done |

## Not in this sprint

- **Next:** Sprint 5 (`sprint-5.md`, plan 018): run and deploy, production hardening, extend safely.
- **Parked 2026-12-23 (Martin):** Epic 3 (languages) and Epic 5 (modules from a core repo); plan 016
  and the template-packs design no longer wait on decisions.
- **10.2 macOS and Windows:** needs those machines.

## Stories that have gone in

| Story | Commit | Notes |
|---|---|---|
| 9.10, 9.11 | `44bb7f4`, `b895fe1`, `bfb796d` | track B: entity `renamedFrom` (snapshot rename, moved regions), `HasMaxLength`, `column-shortened`; samples regenerated |
| 9.13, 9.14, 9.12, 10.1 | `8b9a964`, `dcfa5cb`, `9436cb1`, `a13bab6` | track C: plan-output test off the shared console; bare `NotEmpty` gets brackets, other bare rules refused; schema and health checks try the database once (smoke test 58 s → 1 s); AutoWorkshop (5 rounds, both layouts) and inventory-sqlserver run on SQL Server 2022 |
| 9.3, 8.1 | PR #29 | track A: every link filters its list (`?customerId=`, plan 021; AutoWorkshop round 6 drops its two hand-written list queries); `noOverlap` (plan 022: PostgreSQL exclusion constraint, SQL Server and Marten locks, sample equipment-rental) |
