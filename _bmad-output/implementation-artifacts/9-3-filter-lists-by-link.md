# Story 9.3: Filter lists by a link

Status: ready-for-dev

## Story

As a developer, I want an entity's list to filter by a linked record (`GET /vehicles?customerId=...`), so that I don't hand-write a "list X for Y" query for every link.

## Acceptance Criteria

See Story 9.3 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [ ] Plan: route inference, both adapters, three providers, both API styles (L: plan in `docs/plans/` first)
- [ ] Optional query parameter per `references` field on the paged list
- [ ] Tests per adapter and provider; AutoWorkshop uses it in place of its hand-written query
- [ ] Guide, schema, MCP and sample

## Dev Notes

- Plan 017, gap 6. Moved out of Sprint 3 because it changes route inference for CRUD lists.
- Sprint 4, track A (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
