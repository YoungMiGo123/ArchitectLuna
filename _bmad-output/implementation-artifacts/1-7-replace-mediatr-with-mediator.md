# Story 1.7: Replace MediatR with Mediator in generated solutions

Status: ready-for-dev

## Story

As Martin, I want generated solutions to use a freely licensed mediator, so that client projects
never carry a commercial licence obligation. (Added mid-sprint 2026-12-22: MediatR 13+ needs a
paid licence for commercial use; Mediator by Martin Othamar is MIT licensed and source-generated.)

## Acceptance Criteria

See `planning-artifacts/epics.md`, Story 1.7.

## Tasks / Subtasks

- [ ] Pin `Mediator.Abstractions` and `Mediator.SourceGenerator` per framework; drop `MediatR`
- [ ] New `ArchitectLuna.Adapters.Mediator` (rename of the MediatR adapter) with Mediator message/handler templates (`ValueTask`, `IRequest<T>`/`IRequestHandler<,>`)
- [ ] Registration (`AddMediator`) in the generated Application/Api DI extensions; endpoints and controllers dispatch through Mediator's `ISender`
- [ ] Registry: adapter name `mediator` (default); `mediatr` gives a clear replaced-by message in `new api`, `apply`/spec and `generate`/model validation
- [ ] Update Template, Core and E2E tests; CI matrix and docs
- [ ] Generate and build a Mediator solution and run its own tests

## Dev Notes

- Decision on old values: `mediatr` is **not** silently mapped. An existing project still has
  MediatR package references, so generating Mediator code into it would break its build. The CLI
  stops with a message that names the change and the steps (switch `adapter` to `mediator`, swap
  the packages). Automatic migration of existing projects is out of scope (fits the roadmap's
  `adapter switch`).
- Invariants: both adapters keep the identical HTTP surface (shared endpoint/controller templates).

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story added mid-sprint at Martin's decision |
