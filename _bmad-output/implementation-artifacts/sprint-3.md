# Sprint 3: Evolving a solution safely

- **Dates:** 2026-12-23 (closed the same day: merged to master in PR #24, `41a87f0`)
- **Goal:** a solution built with ArchitectLuna can be grown the way a team grows one (new entities and
  links, fields added, made required, narrowed, renamed and removed, database changes) without breaking
  hand-written code or losing data. Martin's ask: "build a sample from scratch, and see where the gaps
  are ... especially when it comes to adding new things, db changes, entity updates etc. lets use ef
  core with postgres and net 11".
- **Design:** `docs/plans/017-evolving-a-solution-safely.md` (the gap list, ranked).

## How

AutoWorkshop was built from scratch with the tool alone (.NET 11, EF Core, PostgreSQL, Aspire) and
grown over three rounds; every round broke the build or the database. The gaps are ranked in plan
017. The tracks planned there ran one after another in one thread (parallel worktrees weren't
available), on branch `claude/project-thread-wzaxrf`.

## Sprint backlog

| Story | Title | Status |
|---|---|---|
| 9.1 | Results built from entities survive entity changes (`From`, `Projection`) | done |
| 9.2 | Number rules on short, byte, sbyte, ushort, float | done |
| 9.3 | Filter lists by a link (`GET /vehicles?customerId=`) | carried to Sprint 4: touches route inference, both adapters, three providers and both API styles |
| 9.4 | Retry a migration that couldn't be added (`migration-not-added`, `migration-pending`) | done |
| 9.5 | Rename a field and keep its data (`renamedFrom`) | done |
| 9.6 | Warn about risky schema changes (`existing-rows-filled`, EF Core's data-loss warning) | done |
| 9.7 | Index a field (`index: true`) | done |
| 9.8 | Small fixes: `spec init --framework`, no NU1510 on net11.0, `returns:` documented right | done |
| 9.9 | The AutoWorkshop sample (four rounds, .NET 11) | done |

## Stories that have gone in

| Story | Commit | Notes |
|---|---|---|
| Setup | `d766228` | plan 017, epic 9 |
| 9.1, 9.2 | `5075076` | `ResultFactory`, `Record.cs.sbn`, `DefaultValidationRules.CastNumbers` |
| 9.4–9.8 | `3173885` | pending marker, `RenameColumns`, `ExistingRowsWarnings`, `index`, `renamedFrom` |
| 9.8 | `5105519` | `TargetFrameworks.IsInBox`, `spec init --framework`, MCP `init_spec framework` |
| 9.9 | `90a8320`, `9be38be` | `samples/auto-workshop`, `generated-samples/AutoWorkshop`, CI gets 11.0.x |
| Merge | PR #24 (`41a87f0`) | 2026-12-23, at Martin's word "Merge it" |

## Retrospective

- **Done:** 8 of 9 stories. AutoWorkshop (.NET 11, EF Core, PostgreSQL, Clean Architecture, Aspire)
  was grown over four rounds and ran through the AppHost on a fresh database, so the Clean
  Architecture + EF Core + PostgreSQL startup crash reported in Sprint 2 no longer happens there.
- **Carried to Sprint 4:** 9.3 (filter lists by a link), and the gaps plan 017 left open, now stories:
  9.10 rename an entity (gap 13), 9.11 column size from maximum length (gap 14), 9.12 faster smoke
  test (gap 12), 9.13 the two `RemovalMessageTests.Plan_AsksForTheFlag_*` tests that fail on master.
- **Lesson:** the three planned tracks ran one after another in one thread. Sprint 4 gives each track
  its own thread, as Martin prefers.
