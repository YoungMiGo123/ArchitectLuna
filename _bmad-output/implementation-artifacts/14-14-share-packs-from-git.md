# Story 14.14: Share packs from git

Status: done

## Acceptance Criteria

See this story in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Dev Notes

- Martin, 2026-12-23: "It needs to be able to download it from a repo server or nuget store or s3 or azure blob storage. Doesn't really matter. We shouldn't hard code it to git or something."
- Design: `docs/plans/023-pack-sources.md`. Guide: `docs/packs.md`.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

git+https/ssh/file with ref and path; tag/branch resolved to a commit in the lock; shallow fetch into a bare cache repo, tree via git archive through the same archive checks; offline from the cache; moved tag stays pinned until packs update; ext:: transports and hooks off; the person's own git sign-in, never prompting. Proven against a local repo and github.com.

### File List

src/ArchitectLuna.PackSources/** (new project), src/ArchitectLuna.Core/Packs/PackArchive.cs, PackLock.cs, src/ArchitectLuna.Core/Spec/*, src/ArchitectLuna.Core/Model/ArchitectModel.cs, src/ArchitectLuna.Cli/Packs/*, src/ArchitectLuna.Cli/Commands/PacksCommands.cs, tests/ArchitectLuna.Template.Tests/Packs/PackSourceTests.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Done (plan 023) |
