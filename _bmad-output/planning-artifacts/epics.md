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

## Epic 2: AI native, and easy to learn

Make ArchitectLuna equally usable by a person and by an AI agent: a guide for agents, a JSON
Schema, one CLI surface with machine-readable output and exit codes, a Claude skill, a sample
gallery and a detailed user guide. Covers PRD FR10–FR18. Technical design for stories 2.1–2.4
and 2.7: `docs/plans/008-ai-native-cli.md`. Sprint 2 runs two tracks in parallel: **track A**
(2.1–2.4, 2.7: the AI-native surface) and **track B** (2.5, 2.6: samples and human docs).

### Story 2.1: Agent guide (track A)

As an AI agent (or a person new to the tool), I want one guide that explains how to use
ArchitectLuna, so that I can write a correct spec and work in a generated solution without
guessing.

**Acceptance criteria**

- `AGENTS.md` at the root starts with *Using ArchitectLuna* (what it does, spec format, the
  validate → plan → apply workflow, guardrails, how to verify output), then *Changing
  ArchitectLuna*; `CLAUDE.md` points to it.
- `architect-luna guide` prints the same usage guide from the installed tool (no repo needed).
- Every newly scaffolded solution gets an `AGENTS.md` and a `CLAUDE.md` that say it is generated,
  where the spec is, what not to hand-edit and how to re-apply and verify.

### Story 2.2: JSON Schema, `validate` and `schema` (track A)

As a person or an agent writing a spec, I want a JSON Schema and a validate command, so that my
editor autocompletes the spec and I find every mistake before anything is generated.

**Acceptance criteria**

- `schema/architect-luna.spec.schema.json` is in the repo; a test fails if it drifts from the
  definition the loader uses; `architect-luna schema [--output file]` prints or writes it.
- Both sample specs validate against the schema file; the loader and the schema agree on
  allowed keys and option values.
- `architect-luna validate <spec>` reports every error with line, column, path, a stable code
  and a did-you-mean suggestion for misspelt keys and values; nothing is written.
- `spec init` and `spec export` write the editor hint (`# yaml-language-server: $schema=...`)
  and the schema file next to the spec; the repo maps `samples/*.yaml` to the schema for VS Code.

### Story 2.3: One surface for humans and agents (track A)

As an agent driving the CLI, I want structured output and predictable exit codes, and as a
person, I want readable output and helpful `--help`, from the same commands.

**Acceptance criteria**

- `validate`, `plan` and `apply` take `--json` and then print exactly one JSON document on
  stdout; progress and warnings go to stderr.
- `plan <spec>` and `apply --dry-run` show what `apply` would do and write nothing.
- Exit codes: 0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running, 64 bad
  command line; documented in `--help`, the guide and `AGENTS.md`.
- Every command has a description and examples in `--help`; `spec init` creates a commented
  starter spec. Nothing prompts when input or output is redirected.

### Story 2.4: Claude skill that turns a description into a solution (track A)

As Martin, I want to describe an API in plain words and get a building solution, so that I don't
have to write the spec myself.

**Acceptance criteria**

- `.claude/skills/architect-luna/SKILL.md` takes a plain-language description, writes a spec,
  runs `validate --json` until clean, shows the `plan`, applies, builds and tests, and reports
  the endpoints; it never passes `--allow-removals` without the user's say-so.
- It works from this repo (runs the CLI with `dotnet run`) or with the installed tool.

### Story 2.5: Sample gallery covering every option (track B)

As a person or agent learning the tool, I want many sample specs, so that every option and
pattern has a working example to copy.

**Acceptance criteria**

- `samples/` holds specs that together use every spec option and value (adapters, persistence
  providers, architectures, API styles, frameworks, solution formats, apply modes, field forms,
  rules, bespoke commands and queries with routes), each with a header comment saying what it
  shows; every sample validates and applies.

### Story 2.6: Detailed user guide and cookbook (track B)

As a person using the tool, I want a detailed guide with recipes, so that I understand how to work
with it and around its limits.

**Acceptance criteria**

- `docs/` holds a user guide (install, concepts, every command, the spec reference) and a
  cookbook of common tasks and workarounds, linked from the README.

### Story 2.7: Prove both flows from a fresh clone (track A)

As Martin, I want proof that a person and an agent can each go from nothing to a building
solution, so that I can trust the AI-native setup.

**Acceptance criteria**

- From a fresh clone: once following only `--help` (human flow) and once through the skill
  (plain-language request → spec → validate → plan → apply → build → test), both ending in a
  solution that builds and whose tests pass; the transcript summary is in the sprint record.

## Epic 4: Modules, split specs and models, grouped controllers, Wolverine at the DB level

Done (2026-12-22). Technical design and outcome: `docs/plans/012-modules-split-specs-wolverine-db.md`.
Delivered: modules (bounded contexts) with per-module folders/namespaces/routes/DB schema; `include:`
multi-file specs and per-feature model files; one controller per route group with
`[Route("api/.../[controller]")]` and relative action routes; Wolverine durable storage and
transactions on Postgres/SQL Server/Marten; health probes; samples
`commerce` and `clinic`.

## Epic 3: Language-neutral core (multi-language readiness)

> How this joins up with modules imported from a core repo, and the order of work across both:
> `docs/plans/016-reusable-modules-and-languages.md`.

Make Core language-independent so Java, Python, TypeScript, ... can be added as language packs
without changing Core. Covers PRD FR19–FR24. Backlog — stories only, implementation scheduled
separately. Each L-sized story gets its plan in `docs/plans/` before work starts.

### Story 3.1: Neutral field-type vocabulary

As a platform developer, I want specs and the model to use language-neutral field types, so that
one spec can be generated in any language.

**Acceptance criteria**

- **Given** a spec with `uuid`, `string`, `int32`, `int64`, `decimal`, `bool`, `date`,
  `datetime`, `time` or any of them with `?`, **when** it is loaded, **then** the model stores the
  neutral type.
- **Given** a spec with today's C# names (`Guid`, `int`, `long`, `DateTime`, `DateOnly`, `string?`),
  **when** it is loaded, **then** they are accepted as aliases and stored as the neutral type.
- **Given** an unknown type, **when** loaded, **then** an error names the line and the valid types.
- **Given** CRUD synthesis, **then** the `Id` field is `uuid`, not `Guid`.
- **Given** the C# pack, **when** generating, **then** output is byte-identical to today's.

### Story 3.2: Neutral validation-rule vocabulary

As a platform developer, I want validation rules described neutrally, so that each language
renders them with its own validation library.

**Acceptance criteria**

- **Given** rules `required`, `minLength: 3`, `maxLength: 3`, `length: 2`, `min: 0`, `max: 100`,
  `range: [5, 240]`, `email`, `pattern: '^[A-Z]+$'`, **when** loaded, **then** the model stores
  structured rules.
- **Given** today's FluentValidation strings (`GreaterThan(0)`), **when** loaded for the C# pack,
  **then** they still work (mapped when recognised, passed through as raw C# otherwise, with a
  warning that they are C#-only).
- **Given** type-based defaults (`DefaultValidationRules`), **then** they produce neutral rules.

### Story 3.3: `language:` setting and pack-owned vocabularies

As a platform developer, I want the spec to name its language and the pack to own the valid
adapters, persistence providers and API styles, so that Core stops naming .NET frameworks.

**Acceptance criteria**

- **Given** a spec without `language:`, **then** it means `csharp`.
- **Given** `language: csharp`, **then** adapter/persistence/apiStyle are validated by the C# pack;
  `ApiStyle`/`PersistenceProvider` enums and the adapter list leave Core (stored as strings).
- **Given** an existing model.yaml, **when** loaded, **then** it is upgraded via `schemaVersion`
  with no change to generated output.

### Story 3.4: Language-pack seam

As a platform developer, I want one plug-in per language, so that adding a language never touches
Core or another language.

**Acceptance criteria**

- **Given** an `ILanguagePack` contract in Core, **then** it supplies: name, type mapping, naming
  (type/member/file casing, file extension), comment syntax, layer layout (where api/application/
  domain/infrastructure code and module folders go), its adapters and persistence providers, and
  its scaffolder.
- **Given** today's adapters, providers and scaffolding, **then** they move into an
  `ArchitectLuna.Languages.CSharp` pack and every existing test passes unchanged.
- **Given** a spec combining an adapter of one pack with a provider of another, **then** it is
  rejected at load time.

### Story 3.5: Language-neutral generation context

As a platform developer, I want `GenerationContext`/`ProjectTarget` to describe logical layers and
module scoping, not .NET namespaces and projects, so that any language can place its files.

**Acceptance criteria**

- **Given** a pack, **then** it maps each logical layer (+ module) to a physical folder and a
  package/namespace identifier in its own style (Java packages, Python modules, TS paths).
- **Given** the C# pack, **then** paths and namespaces are identical to today's (including
  `Features/{Module}/{Feature}/`).

### Story 3.6: Comment-syntax-aware protected regions

As a developer in any language, I want my hand-written code regions kept on regeneration.

**Acceptance criteria**

- **Given** a pack's comment syntax (`//`, `#`), **then** region markers use it and
  `ProtectedRegionMerger` finds, keeps and hashes them as today.
- **Given** existing C# files, **then** regions behave exactly as before.

### Story 3.7: Pack-owned handler bodies and persistence

As a platform developer, I want persistence providers to belong to a language pack, so that the
handler-body seam (`HandlerBinding`) never carries one language's code into another.

**Acceptance criteria**

- **Given** `HandlerBinding`, **then** its body and dependency type are documented as pack-language
  source, produced only by a provider of the same pack.
- **Given** the Wolverine/database integration (plan 012), **then** it is expressed as a C#-pack
  messaging × persistence integration, not as a Core flag named for one framework.

### Story 3.8: Neutral operational contract

As an operator, I want every generated service, in any language, to expose the same health
probes and ship the same container shape.

**Acceptance criteria**

- **Given** any pack, **then** the generated service exposes `/health/live` (no dependency checks),
  `/health/ready` and `/health/startup` (dependency checks), and a non-root container
  image — specified once, language-independently.
- **Given** the C# pack, **then** today's Dockerfile and compose file satisfy it.

### Story 3.9: Cross-language conformance suite

As a platform developer, I want one test suite every pack must pass, so that languages can't drift.

**Acceptance criteria**

- **Given** a sample spec, **when** a pack generates it, **then** the suite checks: it builds, the
  route table (verb + path) matches a golden file shared by all packs, the response envelope and
  status codes match, and the health probes answer.
- **Given** the C# pack, **then** the suite passes for `samples/clinic` and `samples/commerce`.

### Story 3.10: Second-language spike (TypeScript)

As the team, we want one non-C# pack generating a real service, so that we know the seam holds
before investing in Java and Python.

**Acceptance criteria**

- **Given** `samples/clinic` with `language: typescript`, **when** applied, **then** a TypeScript
  service (framework chosen in the story's plan) is generated, builds, and passes the conformance
  suite with the same route table as the C# output.
- **Given** the spike, **then** gaps found in the seam are fixed in Core or recorded as stories.
