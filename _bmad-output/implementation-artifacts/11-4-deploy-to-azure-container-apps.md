# Story 11.4: Deploy to Azure Container Apps

Status: ready-for-dev

## Acceptance Criteria

See Story 11.4 in `../planning-artifacts/epics.md` (Epic 11) — kept there as the single source.

## Tasks / Subtasks

- [ ] Plan in `docs/plans/` first (L): spec keys, what is written once
- [ ] AppHost ready for `azd`: Container Apps, managed database, Key Vault
- [ ] Pipeline deploy on main after migrations, OpenID Connect sign-in
- [ ] README: one-time setup; environment variables for other hosts

## Dev Notes

- Design and direction: `docs/plans/018-csharp-production-ready.md`.
- Sprint 5, track A (`sprint-5.md`).
- Follow `AGENTS.md` invariants; an existing solution that doesn't set a new key is unchanged by `apply` unless the PR says so.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
