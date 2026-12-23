# Story 9.14: Rules without brackets

Status: done

## Story

As a developer, I want a rule written without brackets, like `NotEmpty`, either to work or to be refused by `validate`, so that a spec that passes the check always builds.

## Acceptance Criteria

See Story 9.14 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] Rules that take nothing get their brackets added in the loader
- [x] Any other rule that doesn't end in a call is an `invalid-value` error with line, path and an example
- [x] Core tests; spec reference updated

## Dev Notes

- Found by the demo thread (2026-12-23): `rules: [NotEmpty]` passed `validate`, and the validator got `RuleFor(x => x.Name).NotEmpty;`, which doesn't build.
- Sprint 4, track C (`sprint-4.md`).

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track C thread)

### Completion Notes

`SpecLoader` checks each rule (entity fields, command fields, query params, single or list form). `NotEmpty`, `NotNull`, `Empty`, `Null`, `EmailAddress`, `CreditCard` and `IsInEnum` become `NotEmpty()` and so on. `GreaterThan` gets "needs its arguments in brackets, like 'GreaterThan(0)'" with that as the suggestion; `Positive` or `NotEmpty().WithMessage` get "isn't a rule call". A generated solution with `rules: [NotEmpty]` builds.

### File List

- `src/ArchitectLuna.Core/Spec/SpecLoader.cs`, `src/ArchitectLuna.Core/Spec/SpecDefinition.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/ModulesAndSplitFilesTests.cs`
- `docs/guide/spec-reference.md`

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created and done (Sprint 4, track C) |
