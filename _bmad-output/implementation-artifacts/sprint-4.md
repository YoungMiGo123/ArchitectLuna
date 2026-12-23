# Sprint 4: Finish evolving safely, and prove what is only built

- **Status:** proposed 2026-12-23, not started. Starts when Martin says go.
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
| 9.3 | Filter lists by a link | A | ready-for-dev |
| 8.1 | No overlapping periods (`noOverlap`) | A | ready-for-dev |
| 9.10 | Rename an entity and keep its table | B | ready-for-dev |
| 9.11 | Column size from maximum length | B | ready-for-dev |
| 9.13 | Fix the two plan-output tests | C | ready-for-dev |
| 9.12 | Faster smoke test | C | ready-for-dev |
| 10.1 | SQL Server at runtime | C | ready-for-dev |

## Not in this sprint

- **Epics 3, 5, 6 (languages, modules from a core repo, markers):** wait on Martin's answers to
  plan 016's "Decisions needed", and on a choice between plan 016 and the template-packs design on
  branch `claude/project-thread-bupy9l` (its plan is numbered 008 and its stories 3.1–3.18, which
  clash with master's numbering; not merged).
- **Epic 7 (versions and upgrades):** backlog; can be scheduled without those decisions.
- **10.2 macOS and Windows:** needs those machines.

## Stories that have gone in

| Story | Commit | Notes |
|---|---|---|
