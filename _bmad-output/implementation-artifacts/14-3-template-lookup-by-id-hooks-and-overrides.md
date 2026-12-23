# Story 14.3: Template lookup by id, hooks and team overrides

Status: done

## Acceptance Criteria

See Story 14.3 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [x] Plan in `docs/plans/` first (L), starting from plan 019 and its background design
- [x] Template registry by id over layers; `include` across layers; hooks
- [x] Strict mode for pack templates; path conflicts stop the run before writing
- [x] Corpus unchanged with no packs

## Dev Notes

- Design: `docs/plans/019-packs-extensible-generation.md`; background `docs/plans/019-packs-background-design.md`
  (its stories 3.1–3.7 are the old numbers for 14.1–14.4 and 13.1).
- Sprint 5, track D (`sprint-5.md`). C# only; packs carry no executable code.
- Follow `AGENTS.md` invariants; a solution with no `packs:` is byte for byte unchanged.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

Plan: docs/plans/020-packs-foundation.md. `TemplateCatalog` layers built-in and packs by id; 7 public hooks in the built-in templates (corpus unchanged); `include` through the layers; strict variables and member access for pack text; added files per solution/feature/entity/command/query with `when`, `output`, `ownership: once`; path conflicts stop the run.

### File List

src/ArchitectLuna.Templates/{TemplateCatalog,BuiltInPack}.cs, built-in .sbn templates, adapters, AdapterRegistry, tests/ArchitectLuna.Template.Tests/Packs/PackGenerationTests.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
