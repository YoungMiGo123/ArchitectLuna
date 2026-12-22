# Story 1.7: Replace MediatR with Mediator in generated solutions

Status: done

## Story

As Martin, I want generated solutions to use a freely licensed mediator, so that client projects
never carry a commercial licence obligation. (Added mid-sprint 2026-12-22: MediatR 13+ needs a
paid licence for commercial use; Mediator by Martin Othamar is MIT licensed and source-generated.)

## Acceptance Criteria

See `planning-artifacts/epics.md`, Story 1.7.

## Tasks / Subtasks

- [x] Pin `Mediator.Abstractions` and `Mediator.SourceGenerator` per framework; drop `MediatR`
- [x] New `ArchitectLuna.Adapters.Mediator` (rename of the MediatR adapter) with Mediator message/handler templates (`ValueTask`, `IRequest<T>`/`IRequestHandler<,>`)
- [x] Registration (`AddMediator`) in the generated Application/Api DI extensions; endpoints and controllers dispatch through Mediator's `ISender`
- [x] Registry: adapter name `mediator` (default); `mediatr` gives a clear replaced-by message in `new api`, `apply`/spec and `generate`/model validation
- [x] Update Template, Core and E2E tests; CI matrix and docs
- [x] Generate and build a Mediator solution and run its own tests

## Dev Notes

- Decision on old values: `mediatr` is **not** silently mapped. An existing project still has
  MediatR package references, so generating Mediator code into it would break its build. The CLI
  stops with a message that names the change and the steps (switch `adapter` to `mediator`, swap
  the packages). Automatic migration of existing projects is out of scope (fits the roadmap's
  `adapter switch`).
- Invariants: both adapters keep the identical HTTP surface (shared endpoint/controller templates).

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

Adapter project renamed to ArchitectLuna.Adapters.Mediator (MediatorAdapter, Templates/Mediator). Packages Mediator.Abstractions + Mediator.SourceGenerator 3.0.2 pinned for net10.0 and net11.0. Handlers return ValueTask; AddMediator registered Scoped (handlers take scoped DbContexts). `mediatr` is not mapped silently: new api, apply/spec and generate stop with migration steps, because an existing project still references the MediatR package. Verified: the billing sample (Mediator, Clean Architecture, in-memory) builds, its own 3 test projects pass, and live POST/GET/validation against the running API behave as before.

### File List

- `src/ArchitectLuna.Adapters.Mediator/*`
- `src/ArchitectLuna.Templates/Templates/Mediator/*`
- `src/ArchitectLuna.Cli/Adapters/AdapterRegistry.cs`
- `src/ArchitectLuna.Cli/Scaffolding/FoundationFiles.cs`
- `src/ArchitectLuna.Cli/Scaffolding/TargetFrameworks.cs`
- `tests/ArchitectLuna.Template.Tests/Scaffolding/MediatorAdapterTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story added mid-sprint at Martin's decision |
| 2026-12-22 | Implemented, tests green, status done |
