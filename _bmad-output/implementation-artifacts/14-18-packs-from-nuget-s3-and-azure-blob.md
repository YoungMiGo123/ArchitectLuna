# Story 14.18: Packs from NuGet, S3 and Azure Blob Storage, with private sign-in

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

One source layer (ArchitectLuna.PackSources, IPackSource + PackSourceRegistry + PackResolver). NuGet via NuGet.Protocol (folder and v3 feeds, nuget.config credentials, credential providers; architect-pack/ in the package; packs pack --format nupkg). S3 via AWSSDK default chain (anonymous for public buckets; AWS_ENDPOINT_URL_S3 for compatible stores). Azure Blob via connection string, SAS or DefaultAzureCredential (anonymous for public containers). https token per host. Proven: NuGet against a folder feed and an authenticated local v3 feed, plus nuget.org; S3 against s3mock and real public AWS S3 (anonymous); Azure Blob against Azurite only (real Azure not reachable from the sandbox).

### File List

src/ArchitectLuna.PackSources/** (new project), src/ArchitectLuna.Core/Packs/PackArchive.cs, PackLock.cs, src/ArchitectLuna.Core/Spec/*, src/ArchitectLuna.Core/Model/ArchitectModel.cs, src/ArchitectLuna.Cli/Packs/*, src/ArchitectLuna.Cli/Commands/PacksCommands.cs, tests/ArchitectLuna.Template.Tests/Packs/PackSourceTests.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Done (plan 023) |
