# Story 1.6: Prove it with two sample solutions, and document it

Status: done

## Story

As Martin, I want sample specs that are generated and built automatically, so that I can trust
the feature and copy a starting point.

## Acceptance Criteria

- Two sample specs live in `samples/` and differ in adapter, persistence and architecture.
- An end-to-end test applies each, builds it, re-applies a changed version, and builds again.
- README, ARCHITECTURE and ROADMAP describe the spec workflow; plan 007 has its Outcome filled.

## Tasks / Subtasks

- [x] Add `samples/billing.yaml` and `samples/catalog.yaml` (different adapter, persistence, architecture)
- [x] E2E `SpecApplyTests` applies, builds, re-applies a changed spec, builds again
- [x] Docs: README spec section, ARCHITECTURE component map, ROADMAP Done, plan 007 Outcome

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

samples/billing.yaml (Mediator, in-memory, Clean Architecture, minimal API, slnx) and samples/catalog.yaml (Wolverine, EF Core Postgres, vertical slice, controllers, sln, on-startup). SpecApplyTests applies both, builds, re-applies grown and shrunk specs, checks hand edits, backups, export round trip, invalid/conflicting/retired inputs: 3 tests, all green. README, ARCHITECTURE, PATTERNS, AGENTS, ROADMAP and workflow docs updated.

### File List

- `samples/billing.yaml`
- `samples/catalog.yaml`
- `tests/ArchitectLuna.EndToEnd.Tests/SpecApplyTests.cs`
- `README.md`
- `docs/ARCHITECTURE.md`
- `docs/ROADMAP.md`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
