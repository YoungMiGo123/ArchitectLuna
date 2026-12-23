# Story 14.10: Pattern packs: new spec keys and the code for them

Status: done

## Acceptance Criteria

See this story in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Dev Notes

- Martin, 2026-12-23: real example packs for whole libraries (chain of responsibility, saga, inbox and outbox, auth and other everyday ones). Design: `docs/plans/024-pattern-packs.md`. Guide: `docs/packs.md`.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

Pack keys (`<pack id>/<name>`) on solution, feature, entity, command and query, checked against the pack's JSON Schema with spec lines; kept in the model as JSON; `for: <key>` templates; `handler.services` and `registrations.*` hooks (PackRegistrations.cs via IHostingStartup); `packages:`. Example packs luna-chain, luna-saga, luna-messaging, luna-auth, luna-resilience, luna-audit, each proven by its `prove.sh` against Postgres.

### File List

src/ArchitectLuna.Core/Spec/SpecExtensions.cs, SpecLoader.cs, SolutionSpec.cs, SpecModelBuilder.cs, SpecDiff.cs, SpecExporter.cs, SpecWriter.cs, SpecSchema.cs, SpecSource.cs; src/ArchitectLuna.Core/Model/*Model.cs; src/ArchitectLuna.Core/Packs/PackElements.cs, PackLoader.cs, PackManifest.cs; src/ArchitectLuna.Templates/TemplateCatalog.cs, BuiltInPack.cs, Templates/{Mediator,Wolverine}/Handler.cs.sbn, Templates/Shared/PackRegistrations.cs.sbn; src/ArchitectLuna.Cli/Packs/PackPackages.cs, Scaffolding/GenerationRunner.cs, SpecApplier.cs, Commands/ValidateCommand.cs; packs/luna-*/; packs/samples/; tests/ArchitectLuna.Template.Tests/Packs/PatternPackTests.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Done (plan 024) |
