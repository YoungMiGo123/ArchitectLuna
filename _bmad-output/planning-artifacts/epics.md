# Epics

## Epic 1: One spec file in, whole solution out

Describe a whole solution in one YAML spec and build or update it with one command. Covers
PRD FR1–FR9. Technical design: `docs/plans/007-spec-file-apply.md`.

### Story 1.1: Spec file format and loader

As a developer, I want a readable YAML spec format with clear error messages, so that I can
describe a solution in one file and find mistakes before anything is generated.

**Acceptance criteria**

- **Given** a spec with solution options, features, entities, fields (shorthand and long form),
  rules, bespoke commands and queries, **when** it is loaded, **then** every value is read into a
  `SolutionSpec` with defaults filled for omitted options.
- **Given** a spec with unknown keys, wrong value types, unknown option values or missing
  required names, **when** it is loaded, **then** all errors are returned together, each naming
  the line and the path of the entry.
- **Given** a spec that is not valid YAML, **when** it is loaded, **then** one error names the line.

### Story 1.2: Spec turned into the Intent Model

As a developer, I want the spec turned into the same model the `add` commands build, so that a
spec-built solution is identical to one built by hand.

**Acceptance criteria**

- **Given** a loaded spec, **when** it is converted, **then** features, entities (with full CRUD
  synthesized), fields, rules, bespoke commands (with kind and route) and queries (with params
  and route) are added through `ModelEditor`, in spec order.
- **Given** duplicate names or route clashes in the spec, **when** it is converted and validated,
  **then** the `ModelEditor`/`ModelValidator` errors are returned and nothing is written.
- **Given** the same spec twice, **when** converted, **then** the two models serialize to
  identical YAML.

### Story 1.3: `apply` builds a new solution from a spec

As a developer, I want `architect-luna apply <spec>` to scaffold and generate a complete
solution, so that one command takes me from spec to building code.

**Acceptance criteria**

- **Given** a valid spec and no existing solution, **when** I run `apply`, **then** the solution
  is scaffolded with the spec's options next to the spec (or under `--output`), the model is
  saved, every file is generated, and it builds.
- **Given** a spec placed inside an existing solution root, **when** I run `apply`, **then** that
  root is used.
- **Given** an invalid spec, **when** I run `apply`, **then** it exits non-zero and writes nothing.
- **Given** a target folder that exists but isn't an ArchitectLuna solution, **when** I run
  `apply`, **then** it refuses with a clear message.

### Story 1.4: Re-apply a changed spec safely

As a developer, I want to edit the spec and re-run `apply`, so that my solution follows the spec
without losing hand-written code.

**Acceptance criteria**

- **Given** an applied spec, **when** I add a feature, entity, field, rule, command or query and
  re-apply, **then** the new code is generated, hand-edited regions are kept, and the run prints
  what was added.
- **Given** a spec whose scaffold settings differ from the solution, **when** I re-apply,
  **then** it refuses, naming each setting, its current value and the spec's value.
- **Given** a spec that removes elements, **when** I re-apply without `--allow-removals`,
  **then** it refuses and lists what would be removed; **with** `--allow-removals`, generated
  files no longer produced are deleted, hand-edited ones are first copied to
  `.architect/removed/`, the manifest is cleaned up, and the solution builds.
- **Given** an unchanged spec, **when** I re-apply, **then** no generated file changes.

### Story 1.5: Export a spec from an existing project

As a developer with a solution built from the old command chain, I want to export a spec from
its model, so that I can switch to the spec workflow.

**Acceptance criteria**

- **Given** a project, **when** I run `architect-luna spec export [path]`, **then** a spec is
  written (default `architect.yaml` in the solution root) containing the scaffold options, entity
  fields and rules, and only the bespoke (non-CRUD) commands and queries.
- **Given** an exported spec, **when** it is applied back to the same project, **then** nothing is
  added or removed.

### Story 1.6: Prove it with two sample solutions, and document it

As Martin, I want sample specs that are generated and built automatically, so that I can trust
the feature and copy a starting point.

**Acceptance criteria**

- Two sample specs live in `samples/` and differ in adapter, persistence and architecture.
- An end-to-end test applies each, builds it, re-applies a changed version, and builds again.
- README, ARCHITECTURE and ROADMAP describe the spec workflow; plan 007 has its Outcome filled.

### Story 1.7: Replace MediatR with Mediator in generated solutions

Added to Sprint 1 on 2026-12-22 at Martin's decision ("Replace MediatR"). MediatR 13 and later
needs a paid licence for commercial use, and every solution ArchitectLuna generates would inherit
it, including ones for larger clients. [Mediator](https://github.com/martinothamar/Mediator)
(MIT licence, source-generated, nearly the same handler shape) replaces it. Wolverine is
unaffected.

As Martin, I want generated solutions to use a freely licensed mediator, so that client projects
never carry a commercial licence obligation.

**Acceptance criteria**

- **Given** `new api`, a spec or `apply` with no adapter named, **when** a solution is created,
  **then** it uses the `mediator` adapter: `Mediator.Abstractions` + `Mediator.SourceGenerator`
  packages (pinned per framework), `Mediator` handler/message shapes, `ISender` dispatch from
  endpoints and controllers, and the same HTTP surface as Wolverine.
- **Given** the old value `mediatr` in `--adapter`, a spec or an existing `model.yaml`, **when**
  the CLI runs, **then** it stops with a clear message saying MediatR was replaced by Mediator,
  why, and what to change. It never silently generates Mediator code into a project whose
  packages are still MediatR.
- **Given** the full test suites, **when** they run, **then** every MediatR case runs against
  Mediator and passes, and a generated Mediator solution builds and its own tests pass.
- No `MediatR` package reference remains anywhere in ArchitectLuna's generated output.
