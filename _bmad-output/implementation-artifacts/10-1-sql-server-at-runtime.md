# Story 10.1: SQL Server at runtime

Status: done

## Story

As a developer choosing SQL Server, I want proof it runs, so that I'm not the first to find out.

## Acceptance Criteria

See Story 10.1 in `../planning-artifacts/epics.md` (Epic 10) — kept there as the single source.

## Tasks / Subtasks

- [x] Run `samples/inventory-sqlserver` and an AutoWorkshop variant on SQL Server through the AppHost
- [x] CRUD, links, unique (409), enums, a hand-written handler, a rename, a removal
- [x] Fix what breaks, or document it in `docs/guide/known-limits.md`

## Dev Notes

- Plans 014 and 015 list "SQL Server was built, never run" as a known limit.
- Sprint 4, track C (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track C thread)

### Completion Notes

Run 2026-12-23 on SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`) through each solution's AppHost (Aspire 17.0.2: SQL Server container, Migrations project, then the Api; data kept in the Docker volume between rounds).

- **AutoWorkshop on `efcore-sqlserver`, Clean Architecture, net11.0:** all five rounds of `samples/auto-workshop` (steps 1–5), migrations applied by the AppHost each round. 33 HTTP checks pass: CRUD and paging, a link to a missing record (400), deleting a customer that still has vehicles (409), unique email and registration (409), enum default, set and unknown value (400), all five hand-written handlers, Phone made required, `int` → `short`, field rename Phone → MobileNumber with data kept, removal of Vehicle.Model with the row kept, entity rename Mechanic → Technician (`RenameTable`, FK renamed, row and link kept) and `MaximumLength(120)` → `nvarchar(120)`.
- **The same on vertical slice, net10.0:** the same 33 checks pass.
- **`samples/inventory-sqlserver`** (Clean Architecture, controllers, `on-generate`): runs; CRUD, rule 400, data kept across a restart. `AdjustStock` answers 500 until its handler is written (by design).
- Nothing broke, so nothing went into `docs/guide/known-limits.md`. Not covered: SQL Server with Wolverine, and `on-startup`.

### File List

- `samples/inventory-sqlserver/README.md`
- Test driver used by hand (not committed): five rounds of the AutoWorkshop recipe with `persistence: efcore-sqlserver`, an HTTP check script per round

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done (Sprint 4, track C) |
