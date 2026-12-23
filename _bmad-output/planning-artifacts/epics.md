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

> **Parked 2026-12-23** (plan 018): no second language until C# is proven. Stories 3.4 and 3.5 survive
> as plumbing in story 13.4 (one seam, C# only); 3.6 is folded into 13.4; the rest wait.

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

### Story 3.11: Language packs as separate programs

As a developer of another language, I want to write its pack in that language, so that packs can be built and released without changing Luna.

**Acceptance criteria**

- **Given** a pack installed as a program, **when** `apply` runs, **then** Luna sends it the validated model as JSON and receives files; Luna writes them, so protected regions, `plan` and backups work as for a built-in pack.
- **Given** a pack that isn't installed, **then** the error says how to install it. Neither a spec nor a module can install or start one.
- **Given** an installed pack, **then** its version and hash are in `architect.lock`, and a changed hash stops `apply`.
- **Given** the TypeScript pack of 3.10, **then** it passes the conformance suite (3.9) as a separate program.

## Epic 5: Reusable modules from a core repo

> **Parked 2026-12-23** (plan 018): revisit after the day-to-day pilot (13.5).

Keep business modules (billing, bookings, identity) in one core repo, import them into any solution by
name and version, and generate them in that solution's language. Covers PRD FR25–FR31. Backlog. Design,
safety rules and open decisions: `docs/plans/016-reusable-modules-and-languages.md`.

Do stories 3.1 and 3.2 (neutral types and rules) first: every module written with C# names is one to
convert later. The other Epic 3 stories aren't needed for 5.1–5.7.

### Story 5.1: Module manifest (`module.yaml`)

As a platform developer, I want one file that says what a module is, so that Luna and other teams can use it without reading its code.

**Acceptance criteria**

- **Given** a folder with `module.yaml` (name, version, description, `luna` version range, `requires`, `settings`, `languages`) and `features/`, **when** it is validated, **then** errors carry file, line, column and a suggestion, like a spec's.
- **Given** `features/`, **then** the format is the normal feature file, unchanged.
- **Given** a setting with a type and default, **then** a value of the wrong type is an error. A secret setting names an environment variable and never holds a value.
- **Then** a JSON Schema for `module.yaml` is published next to the spec's.

### Story 5.2: Import a module by source and version, with a lock file

As a developer, I want to list a module in my spec and get exactly that version every time, so that every machine and pipeline builds the same code.

**Acceptance criteria**

- **Given** `modules: [{ source, version, settings }]` with a git address or a local folder, **when** `apply` runs, **then** the module's features are added to the model under its module name and generated like the solution's own.
- **Given** the first apply, **then** `architect.lock` records source, version, commit and content hash; later applies use it, and work offline once cached.
- **Given** a tag that now points at another commit, **then** `apply` stops and says so.
- **Given** modules that require others, **then** those are resolved too; incompatible versions are an error naming who asked for each.
- **Given** `moduleSources`, **then** any other source is refused.
- **Given** a module containing scripts or programs, **then** nothing in it is run during `apply`.
- **Given** a spec without `modules:`, **then** nothing changes.

### Story 5.3: Module commands and MCP tools

As a person or an agent, I want to add, list and update modules with a command, so that I don't edit the spec and lock by hand.

**Acceptance criteria**

- **Given** `module add <source> --version <v>`, **then** the spec and lock are updated, keeping the spec's comments.
- **Given** `module list`, **then** it shows each module, its version and any newer one.
- **Given** `module update <name>`, **then** it shows the plan first; removals still need `--allow-removals`.
- **Then** each command has `--json`, stable exit codes and an MCP tool.

### Story 5.4: Modules bring their own handlers and SQL

As a module author, I want my custom handlers and SQL to come with the module, so that importing it gives working business logic, not stubs.

**Acceptance criteria**

- **Given** a handler body for the solution's language and persistence, **then** it is generated into the handler's protected region; without one, the normal stub is generated and listed in `handlersToWrite`.
- **Given** a handler the team edited, **when** the module is upgraded, **then** the team's version stays, and `plan` says so if the module's version also changed.
- **Given** a module's SQL, **then** it goes to the solution's Migrations project: grate's `Scripts` for Marten, an EF Core migration for EF Core (no grate there).
- **Given** settings, **then** handlers read them from generated configuration, not from text pasted into code.

### Story 5.5: Links between modules and ownership

As a developer, I want my entities to link to a module's, so that a booking can have an invoice.

**Acceptance criteria**

- **Given** `references: Billing.Invoice`, **then** existence checks, foreign key and delete guard work as for a link inside the solution.
- **Given** a spec that adds a field to a module's entity, **then** it is an error that suggests an entity of one's own.
- **Given** two modules with an entity or route of the same name, **then** it either works because it is qualified, or is reported with both sources.

### Story 5.6: Create and test a module in the core repo

As a module author, I want to start a module and prove it works in every setup it claims, so that a release doesn't break the solutions that use it.

**Acceptance criteria**

- **Given** `module new <name>`, **then** a valid module folder is created. **Given** `module extract <feature>`, **then** one is made from a feature of an existing solution, handlers included.
- **Given** `module test`, **then** a throwaway solution per declared language and persistence is generated, built, and checked with the module's HTTP tests, one build at a time by default.
- **Given** a removed or changed field, route or setting since the last release, **then** `module test` fails unless the major version went up.

### Story 5.7: Pilot: one real module in two solutions

As Martin, I want one real module used by two solutions, so that I know this works before more modules are built.

**Acceptance criteria**

- **Given** the pilot module, **when** two solutions import it, **then** both build, pass its tests, and need no copied code.
- **Given** one fix in the core repo, **when** both upgrade, **then** both have it, and hand-written code is intact in each.
- **Then** what was awkward is recorded as stories.

### Story 5.8: Modules used as a package

As a platform developer, I want modules that must be the same everywhere (auth, auditing) used as a package, so that nobody can change them and fixes arrive with a version.

**Acceptance criteria**

- **Given** `mode: package` for a language, **then** the package reference and registration are generated, not the source.
- **Given** the same module in `source` mode for another language, **then** both expose the same HTTP surface.
- **Given** the package needs tables, **then** the solution's Migrations project creates them.

## Epic 6: Markers for generated code

Anyone opening a file should see at once whether Luna generated it, which parts are theirs, and where
to make a change instead. Today a generated file says nothing: only `.architect/manifest.json` knows.
Covers PRD FR32–FR35. 6.1–6.4 scheduled for Sprint 5 track C (plan 018); 6.5 is folded into 13.4.

### Story 6.1: A header on every generated file

As a developer, I want every file Luna writes to say so at the top, so that I don't put work into code that the next `apply` replaces.

**Acceptance criteria**

- **Given** a file that `apply` rewrites, **then** its first lines say that ArchitectLuna generated it, which feature and operation of the spec it comes from, and that changes are lost.
- **Given** a file with protected regions, **then** the header says that code between the region markers is kept.
- **Given** a file written once (`Program.cs`, AppHost, Migrations project), **then** it says that it was created by Luna and is the team's to edit.
- **Then** the header has no date, tool version or machine path, so an unchanged spec gives an unchanged file.
- **Then** it doesn't use `<auto-generated>` on files that hold hand-written code: compilers, analysers and `dotnet format` skip those files.
- **Given** JSON or another format without comments, **then** no header is added; the manifest covers it.
- **Given** an existing solution, **when** the new version is applied, **then** only headers are added: regions are kept, and the header isn't reported as a lost edit.

### Story 6.2: Record where each file came from

As a developer, I want to trace a file to the part of the spec that made it, so that I know what to change.

**Acceptance criteria**

- **Given** a generated file, **then** the manifest records its kind (generated, has regions, written once), feature, operation, and module with version when it was imported.
- **Given** `architect-luna explain <file>`, **then** it prints that, with the spec file and line, and whether the file or a region was edited by hand. It has `--json` and an MCP tool.
- **Given** an older manifest, **then** it still loads, and the next `apply` fills this in.

### Story 6.3: Markers that Git, reviews and coverage understand

As a reviewer, I want pull requests to show what people wrote, so that review time goes there.

**Acceptance criteria**

- **Given** a new solution, **then** `.gitattributes` marks files without hand-written regions `linguist-generated`, so GitHub folds them in a diff.
- **Given** a file with regions, **then** it isn't folded.
- **Given** C#, **then** generated types that hold no hand-written code can be left out of code coverage.
- **Given** `architect-luna changes`, **then** it lists only the hand-written code in the solution.

### Story 6.4: Warn before generated code is edited

As a developer or an agent, I want to be told when I edit generated code, so that I change the spec instead.

**Acceptance criteria**

- **Given** the generated `AGENTS.md`, **then** it explains the header and tells agents to change the spec or a region, never the rest.
- **Given** `architect-luna check`, **then** it exits with an error when generated code was edited outside a region or is out of date with the spec, and names each file. It suits a pipeline or a pre-commit hook.
- **Given** no such edits, **then** it passes and writes nothing.

### Story 6.5: The same markers in every language

As a platform developer, I want each language pack to use the same header and region markers in its own comment style, so that the tools above work for all of them.

**Acceptance criteria**

- **Given** a pack's comment syntax (3.6), **then** headers and regions use it.
- **Given** the conformance suite (3.9), **then** it checks that every generated file has the right header.

## Epic 7: Versions and upgrades

Luna will keep changing after solutions are made with it. Today nothing records which version made a
solution, `apply` with a newer Luna quietly brings its new output, and files written once (`Program.cs`,
project files, the exception handler) never get later fixes. This epic gives Luna versions people can rely
on and a reviewed way to move a solution from one to the next. Covers PRD FR37–FR43. 7.1–7.5 proposed for Sprint 6 (plan 018); 7.6–7.9 backlog.

Do 7.1 first, before many more solutions exist: a solution made without a recorded version can only be
guessed at later. 7.2 costs little and can go with it. 7.3 and 7.4 come next; the rest builds on them.

Not to be confused with `apiVersion`, which is the version of a solution's own API.

### Story 7.1: Record which Luna version a solution uses

As a developer, I want a solution to say which Luna version generated it, so that everyone and every pipeline uses the same one and an upgrade knows where it starts.

**Acceptance criteria**

- **Given** a new solution, **then** `.architect/manifest.json` holds the version, and `.config/dotnet-tools.json` pins the CLI to it, so `dotnet tool restore` gives everyone the same one.
- **Given** a solution without a recorded version (made before this story), **then** it counts as `before 0.3` and still works.
- **Given** an older tool on a newer solution, **then** `apply` stops and names the version to install.
- **Given** a newer tool on an older solution, **then** `plan` and `apply` say so and point to `upgrade` (7.3).
- **Then** the version is in the manifest only, not in generated files (see 6.1).

### Story 7.2: Rules for version numbers, and a changelog

As a person who owns a solution, I want the version number to tell me what an upgrade can break, so that I know when to plan time for it.

**Acceptance criteria**

- **Then** the rules are written down. Patch: fixes only. Minor: new keys or output, and existing solutions still build with the same routes, data and responses. Major: anything a client, a database or hand-written code could notice.
- **Given** a change to templates or defaults, **then** its pull request says which of these it is and adds a changelog entry, with what a solution owner has to do.
- **Given** `architect-luna changelog --from 0.2.0`, **then** it prints only the entries after that version. It has `--json`.
- **Given** a new default (as versioned routes were), **then** existing solutions keep the old one until their owner changes it.
- **Then** the publish workflow takes the version from the repo instead of the run number, and tags the commit.

### Story 7.3: An `upgrade` command that shows its plan first

As a developer, I want to upgrade a solution to a newer Luna in one reviewed step, so that it isn't mixed up with changes to my spec.

**Acceptance criteria**

- **Given** `architect-luna upgrade --plan`, **then** it lists the changelog entries, files that change, steps to run (7.4) and what needs a person, and writes nothing.
- **Given** `upgrade`, **then** it runs the steps in order, regenerates, builds, and records the new version only when that worked.
- **Given** a spec that also has changes not applied yet, or uncommitted files in Git, **then** it stops and says so.
- **Given** hand-written regions, **then** they are kept; stale ones and overwritten edits are reported as `apply` does.
- **Given** a failure, **then** it says which step failed and how to go back. Running it again continues safely.
- **Then** it has `--json`, stable exit codes and an MCP tool.

### Story 7.4: Upgrade steps for files Luna writes only once

As a developer, I want `Program.cs`, project files and the exception handler to get fixes too, so that an old solution isn't stuck with old behaviour.

**Acceptance criteria**

- **Given** a release that changes a file written once, **then** it comes with a numbered step that makes the change in an existing solution. Steps run once, in order, across several versions.
- **Given** a file nobody edited (its hash is in the manifest), **then** the step replaces it.
- **Given** an edited file, **then** the step merges the change when it doesn't touch the edited lines; otherwise it leaves the file alone and shows the change to make by hand.
- **Given** a solution from before the hashes, **then** these files count as edited.
- **Then** a step never changes a database. It can add a migration for the Migrations project to run.

### Story 7.5: First steps: Migrations project and 409 handler

As the owner of a solution made with 0.1, I want the Migrations project and the constraint handling that new solutions get, so that I don't have to generate it again.

**Acceptance criteria**

- **Given** an EF Core solution without a Migrations project, **when** its owner chooses this step, **then** the project is added, existing migrations move to it, and the AppHost and Compose run it.
- **Given** a database that was created without migrations, **then** the first one is recorded as already done, so that nothing is created twice or lost.
- **Given** Marten, **then** the project is added with grate and an empty `Scripts` folder.
- **Given** an old `ProblemDetailsExceptionHandler.cs`, **then** a broken constraint answers 409 afterwards.
- **Then** both are tested on a database with rows.

### Story 7.6: Package and .NET upgrades

As a developer, I want Luna to move a solution to newer packages and a newer .NET, so that security fixes reach every solution.

**Acceptance criteria**

- **Given** a newer Luna, **then** `upgrade` raises the packages Luna added to its tested versions. It never lowers one, and leaves the team's own packages alone.
- **Given** `framework: net11.0` in the spec of a net10.0 solution, **then** `upgrade` changes the projects, Dockerfile and packages. Today this setting is fixed.
- **Given** a security advisory for a package Luna pins, **then** a patch release raises it.

### Story 7.7: Versions for the spec and model formats

As a developer, I want old specs to keep working when the format changes, so that upgrading Luna doesn't mean rewriting them.

**Acceptance criteria**

- **Given** a renamed or removed key, **then** the old one works with a warning for at least one minor version, and `upgrade` rewrites it, keeping comments.
- **Given** an older `model.yaml` or manifest, **then** it is converted when loaded. `schemaVersion` exists today but nothing reads it.
- **Given** a newer format than the tool knows, **then** it stops and names the version needed.
- **Then** each release publishes its own JSON Schema.

### Story 7.8: Test upgrades from every released version

As a maintainer, I want each release tested on solutions made by older ones, so that an upgrade that breaks something is found before release.

**Acceptance criteria**

- **Given** a release, **then** a small solution it generated, with hand-written regions and edits, is kept as test input.
- **Given** a change to Luna, **then** each kept solution is upgraded, built and tested, and its database keeps its rows.
- **Given** a changed route, response or column that the changelog doesn't mention, **then** the test fails.

### Story 7.9: See which solutions are behind

As the person who runs the factory, I want a list of solutions with their Luna version, so that I know which to upgrade first.

**Acceptance criteria**

- **Given** `architect-luna status <folder>`, **then** it lists each solution below it with its version, the latest version, and whether security fixes or breaking changes lie between.
- **Given** `--json`, **then** a pipeline can use it to open an upgrade pull request per solution.
- **Given** imported modules (Epic 5), **then** their versions are listed too.

## Epic 8: Business rules in the spec

Rules about stored data that today need hand-written database code. Covers PRD FR44. Backlog.

### Story 8.1: No overlapping periods (`noOverlap`)

As a developer, I want to say in the spec that two bookings of the same machine can't overlap, so that double bookings are impossible without writing database code.

**Acceptance criteria**

- **Given** an entity with `noOverlap: { from: StartDate, to: EndDate, per: MachineId }`, **when** a create or update overlaps an existing row with the same `MachineId`, **then** it answers 409 and says what overlaps.
- **Given** many simultaneous requests for the same dates, **then** exactly one succeeds, with every persistence provider that stores data.
- **Given** EF Core on PostgreSQL, **then** `apply` adds a migration with an exclusion constraint. Marten and SQL Server have no such constraint ready to use, so the plan for this story chooses how they guarantee it.
- **Given** the spec, **then** it says whether the end counts as taken (a booking until the 5th and one from the 5th).
- **Given** soft-deleted rows, **then** they don't count. An optional `to` that is empty means no end.
- **Given** existing rows that already overlap, **then** the migration fails with a clear message and changes nothing.
- **Given** a field that doesn't exist, or `from` and `to` of different types, **then** the spec is invalid, with line and column.

## Epic 9: Evolving a solution safely

Gaps found by building `samples/auto-workshop` from scratch with the tool alone and growing it over three
rounds (docs/plans/017-evolving-a-solution-safely.md). Sprint 3 (9.1, 9.2, 9.4–9.9 done, PR #24); 9.3 and
9.10–9.13 (the gaps plan 017 left open) are proposed for Sprint 4.

### Story 9.1: Results built from entities survive entity changes

As a developer, I want a result that returns an entity to be built by generated code, so that adding or removing a field doesn't break my handlers.

- **Given** an operation with `returns: <Entity>`, **then** its result has `From(entity)` and `Projection`, regenerated with the entity.
- **Given** a handler written with them and a field added or removed, **then** the solution still builds after `apply`.

### Story 9.2: Number rules on small types

- **Given** `InclusiveBetween(1950, 2100)` on a `short` (or `byte`, `sbyte`, `ushort`, `float`) field, **then** the validator compiles.

### Story 9.3: Filter lists by a link

- **Given** a field with `references`, **then** the entity's paged list takes it as an optional query parameter (`GET /vehicles?customerId=...`), with every adapter and provider.

### Story 9.4: A migration that couldn't be added is retried

- **Given** `apply` changes the entities and the migration can't be added, **then** `apply` warns (`migration-not-added`) with the errors only, and the next `apply` adds it.

### Story 9.5: Rename a field and keep its data

- **Given** `{ name: MobileNumber, renamedFrom: Phone }`, **then** `apply` needs no `--allow-removals`, and the migration renames the column.

### Story 9.6: Warn about risky schema changes

- **Given** a change EF Core says may lose data, **then** `losesData` is true. **Given** a new required column or a nullable column made required without `default`, **then** a warning names the value existing rows get.

### Story 9.7: Index a field

- **Given** `index: true` on a field, **then** EF Core and Marten get an index.

### Story 9.8: Small fixes

- `spec init --framework`; no pruned-package warnings on net11.0; the guide shows `returns: [Name: Type]` correctly.

### Story 9.9: The AutoWorkshop sample

- **Given** `samples/auto-workshop`, **then** its recipe applies three spec versions with hand-written handlers, builds after each, and renames a column without losing data.

### Story 9.10: Rename an entity and keep its table

As a developer, I want to rename an entity without losing its rows, so that a better name doesn't cost data (plan 017, gap 13).

- **Given** an entity with `renamedFrom: OldName`, **then** `apply` needs no `--allow-removals`, and the EF Core migration renames the table (and its keys, indexes and links) instead of dropping and creating it.
- **Given** links to the renamed entity, **then** their `references` follow the new name, or the spec is invalid with line and column.
- **Given** Marten, **then** the guide says what happens to stored documents.

### Story 9.11: Column size from maximum length

As a developer, I want `MaximumLength(n)` to size the column, so that the database enforces what the validator checks (plan 017, gap 14).

- **Given** a string field with `MaximumLength(n)`, **then** EF Core maps it to `varchar(n)` (`nvarchar(n)` on SQL Server) and `apply` adds the migration.
- **Given** a shorter length on an existing field, **then** `plan` and `apply` warn that existing values may not fit.

### Story 9.12: Faster smoke test

- **Given** a generated solution with no database running, **then** its smoke test finishes in seconds, not ~60 s (it waits on the database check today) (plan 017, gap 12).

### Story 9.13: Fix the two plan-output tests

- **Given** `RemovalMessageTests.Plan_AsksForTheFlag_OnlyWhenApplyWouldRefuse`, **then** it passes on master. Today both cases fail (the recorded console output doesn't hold "1 to delete"), so the Template suite is 729 of 731.
- The test checks the printed plan without relying on the shared console recording.

### Story 9.14: Rules without brackets

- **Given** a rule that takes nothing written without brackets (`rules: [NotEmpty]`), **then** the brackets are added and the solution builds.
- **Given** any other rule that doesn't end in a call (`GreaterThan`, `NotEmpty().WithMessage`), **then** `validate` reports `invalid-value` with line, column and an example, instead of a validator that doesn't build (found by the demo thread, 2026-12-23).

## Epic 10: Proven on every database and platform it claims

The tool builds code for options it has never run. Covers what was built but not proven at runtime.
GitHub Actions stay manual-only by Martin's choice (2026-12-22), so these runs are by hand or by a thread.

### Story 10.1: SQL Server at runtime

As a developer choosing SQL Server, I want proof it runs, so that I'm not the first to find out (plan 014 and 015 known limits: "SQL Server was built, never run").

- **Given** `persistence: efcore-sqlserver` in both layouts, **when** the solution runs through its AppHost on a fresh SQL Server, **then** migrations apply, CRUD, links, unique (409), enums and a hand-written handler work.
- **Given** a rename and a removal, **then** the migrations behave as on PostgreSQL.
- Findings are fixed or written into `docs/guide/known-limits.md`.

### Story 10.2: Install and run on macOS and Windows

- **Given** the getting-started steps for macOS and Windows in `docs/guide/getting-started.md`, **when** followed on each system, **then** a sample applies, builds, tests and runs. The steps were written but never run on those systems.

## Epic 11: Run and deploy a generated service end to end

A generated service goes from `apply` to running in Azure through a pipeline, with nothing written by
hand. Design: `docs/plans/018-csharp-production-ready.md` ("The default deploy path"). Covers PRD
FR45–FR49. Sprint 5 track A (11.1–11.4); 11.5 Sprint 6.

### Story 11.1: Integration tests on a real database

As a developer, I want generated tests that call the API against a real database, so that `dotnet test` proves CRUD, links, unique (409) and migrations, not just that the app starts.

- **Given** EF Core (PostgreSQL or SQL Server) or Marten, **then** the test project starts the database in a throwaway container (Testcontainers), applies the migrations and calls every generated endpoint.
- **Given** no container runtime, **then** these tests are skipped with a message, and the fast tests still run.

### Story 11.2: Migrations as a deploy step

As the person who deploys, I want the database changed by the pipeline before the new version starts, so that production never migrates itself at startup.

- **Given** EF Core, **then** the solution can build a migration bundle (or an idempotent SQL script) with one documented command, and the pipeline runs it before the deploy.
- **Given** `database.applyMode: on-startup`, **then** it runs in Development only; production refuses it with a clear log line.

### Story 11.3: A generated CI pipeline

As a developer, I want every generated solution to come with a working pipeline, so that each push is built, tested and packaged.

- **Given** `ci: github-actions` (the default), **then** `.github/workflows/` builds, runs fast and integration tests, and builds and pushes the container image, tagged with the commit.
- **Given** `ci: azure-devops`, **then** `azure-pipelines.yml` does the same; **given** `ci: none`, nothing is written.
- **Given** the pipeline file was edited, **then** `apply` keeps the edits (written once, or protected regions).

### Story 11.4: Deploy to Azure Container Apps

As the person who deploys, I want one documented path from the pipeline to a running service, so that a new service is live the day it is built.

- **Given** `deploy: azure-container-apps`, **then** the AppHost is ready for `azd` (Container Apps, Azure Database for PostgreSQL or Azure SQL, Key Vault for the connection string), and the pipeline deploys on the main branch after the migration step, signing in by OpenID Connect.
- **Given** the README, **then** it lists the one-time setup (subscription, `azd init`, pipeline secrets) and the environment variables for running the image anywhere else.
- L: needs its own plan in `docs/plans/` first (spec keys, what is written once).

### Story 11.5: Prove it: AutoWorkshop deployed and torn down

- **Given** an Azure subscription, **when** AutoWorkshop is pushed, **then** the pipeline deploys it, the health and CRUD checks pass against the public address, and the environment is deleted afterwards. Needs a subscription from Martin.

## Epic 12: Production hardening

What a service needs before real users and data. Plan 018. Covers PRD FR50–FR53. Sprint 5 track B
(12.1–12.3); 12.4 Sprint 6.

### Story 12.1: Authentication and authorization

As a developer, I want to say in the spec who may call what, so that a generated service isn't open to anyone.

- **Given** `auth: { type: jwt, authority: ..., audience: ... }` (Entra ID or any OpenID Connect issuer), **then** every endpoint requires a valid token unless marked `public: true`.
- **Given** `policy: <name>` on a feature or operation, **then** the endpoint requires it, and the policy is defined in a protected region.
- **Given** the generated tests, **then** they get a test token, and a call without one answers 401.

### Story 12.2: Rate limits, CORS and security headers

- **Given** a generated service, **then** it has a default rate limit, CORS from configuration (none allowed by default), security headers, a request size limit and HTTPS redirection outside Development, each changeable in configuration.

### Story 12.3: Concurrency and timeouts

- **Given** `concurrency: true` on an entity, **then** it gets a row version; an update with a stale version answers 409.
- **Given** a request, **then** it has a configurable timeout, and shutdown waits for requests in flight.

### Story 12.4: Observability checked end to end

- **Given** the deployed service, **then** traces, metrics and logs arrive in Application Insights (or any OpenTelemetry endpoint) with the correlation id, and the README says where to look.

## Epic 13: Extend existing solutions safely

A solution is changed for years after `apply` first wrote it. Plan 018. Covers PRD FR54–FR57. 13.2 and 13.4 are now part of Epic 14 (plan 019).

### Story 13.1: Render every file, then write

- **Given** a template that fails while rendering, **then** `apply` writes nothing and names the template and the entity; today earlier files are already written (found in the template-packs spike). Sprint 5 track D (moved from C: it is the first step of the pack engine, plan 019).

### Story 13.2: Team template overrides

As a team, I want to change the shape of generated code without forking the tool, so that our conventions are in every solution.

- Superseded 2026-12-23 by 14.3 (template lookup by id with team overrides and hooks), plan 019.

### Story 13.3: Extension points outside generated files

- **Given** an entity or operation, **then** custom code can live in a partial class or a hook file that `apply` never writes, so most changes need no protected region. Sprint 6.

### Story 13.4: Language plumbing: one seam for C#

- Superseded 2026-12-23 by Epic 14 track E (14.5–14.9): turning today's C# output into the built-in `dotnet-api` pack is the language seam, C# only. Plan 019.

### Story 13.5: Day-to-day pilot

- **Given** one real service built and run with the tool for a few weeks, **then** every gap found is a story, and languages are reconsidered only after it. Sprint 6.

## Epic 14: Packs: extensible generation (C# only)

Teams build, share and import packs that change what Luna generates: patterns (saga, chain of
responsibility), mapping, house rules and whole architectures, without forking the tool. Design:
`docs/plans/019-packs-extensible-generation.md`, building on the 2026-12-22 template-packs design
(`docs/plans/019-packs-background-design.md`). Covers PRD FR58–FR66. Sprint 5 track D
(14.1–14.4 and 14.17, with 13.1); Sprint 6 tracks E (14.5–14.9), F (14.10–14.12, 14.15, 14.16) and
G (14.14); 14.13 later.

### Story 14.1: Golden output corpus

As a maintainer, I want every generated byte pinned by a test, so that moving C# output into packs can't change it unnoticed.

- **Given** the sample specs and edge specs, **when** the corpus test runs, **then** every adapter × persistence × layout × API style combination renders in memory, without `dotnet`, and each file's hash is compared with `tests/golden/`.
- **Given** a changed byte, **then** the test names the combination, file and first differing line; an update script accepts an intended change.

### Story 14.2: Pack manifest and loader

As a pack author, I want a documented `pack.yaml`, so that I can say what my pack adds and needs.

- **Given** a pack folder, **then** `id`, `version`, `engine` range, `extends`, `options`, `templates` (id, override, fill, path, for, when, output, ownership, public) and `elements` are read; each error names the field and file.
- **Given** an override or fill of an id the base doesn't mark public, **then** loading fails, listing the public ids.

### Story 14.3: Template lookup by id, hooks and team overrides

As a team, I want my pack's templates and hooks to win over the base's by id, so that I change only what I need.

- **Given** the built-in pack and extension packs, **then** the last layer that overrides or fills an id wins, `include` resolves the same way, and two packs writing one path without an override stop the run before anything is written.
- **Given** an empty hook in a base template filled by a pack, **then** only that spot changes.
- **Given** a pack template with an unknown variable, **then** rendering fails with pack, template, line and variable.
- **Given** no packs, **then** the golden corpus is unchanged. (Absorbs 13.2.)

### Story 14.4: Packs in the spec, a lock file, and the local prototype loop

As a developer, I want to point my spec at a pack folder on my machine and re-apply as I change it, so that I can prototype a pack and build with it without publishing anything.

- **Given** `packs: [{ source: ../my-packs/saga }]` (a relative or absolute folder), **then** `apply` loads it straight from the folder, and `.architect/packs.lock` records id, version, source and content hash, including `dotnet-api`.
- **Given** an edit in that local folder, **when** `apply` runs again, **then** the new pack content is used with no publish step, and `plan` and `apply` say which pack changed and which files change because of it.
- **Given** `--locked` (for CI), **then** any pack whose content differs from the lock stops the run and names it; `packs update` accepts changes on purpose.
- **Given** `packs list`, **then** each pack, version, source, hash and what it overrides is shown.
- **Given** no `packs:`, **then** behaviour and output are exactly as today.

### Story 14.5: The built-in `dotnet-api` pack replaces the registries

- **Given** today's output, **then** it is declared as the built-in pack `dotnet-api` (options, defaults, layouts, templates by id); the adapter and persistence registries become the pack's catalog; the corpus is unchanged.

### Story 14.6: Foundation, infrastructure and project files become templates

- **Given** the C# that builds foundation, infrastructure, project and test files, **then** their text lives in templates with ids, and the corpus is unchanged.

### Story 14.7: Persistence code becomes templates

- **Given** the EF Core, Marten, in-memory and none generators, **then** entity configuration, DbContext or store, registration, initialiser, health check and handler bodies are templates per provider, and the corpus is unchanged.

### Story 14.8: Adapter fragments become templates, with public hooks

- **Given** the Mediator and Wolverine adapters, **then** their C# fragments come from templates, and the base templates expose documented hooks: before and after the storage call in a handler, endpoint metadata, extra validator rules, extra registrations, extra usings, and the mapping step.

### Story 14.9: Solution and project files without the dotnet CLI

- **Given** `apply`, **then** `.slnx`/`.sln` and every `.csproj` are rendered from templates (`dotnet new sln`, `sln add`, `add package` no longer called), `.sln` project GUIDs are stable, and every generated solution still builds. The one story allowed to update the corpus, for solution files only.

### Story 14.10: Pattern packs: new spec keys and the code for them

As a team, I want to add our own patterns to the spec and have Luna generate them, so that a saga or a chain of responsibility is written once, in a pack.

- **Given** a pack that declares spec keys with a JSON Schema (for example `acme/saga:` on a feature with its steps and compensations, `acme/pipeline:` on an operation with its handlers in order), **then** `validate` and the schema include them, and a misspelt key is an error.
- **Given** templates declared `for:` those keys, **then** one file set is generated per use, tracked in the manifest, and removed through the removal guard when the key is removed.
- **Given** the example packs `saga` and `chain-of-responsibility`, **then** a sample using each builds and its generated tests pass.

### Story 14.11: Mapping as a choice

As a team, I want to choose how requests, entities and responses are mapped, so that we can use a mapping library or the stock mapping.

- **Given** no setting, **then** the stock hand-written mapping is generated, unchanged.
- **Given** `mapping: <pack id>` with a mapping pack, **then** its templates fill the mapping hook and add its package and registration; the example `mapster-mapping` pack builds and passes the sample's tests.

### Story 14.12: Architecture packs: a team's project template

As a team, I want to define the projects, folders and layering our code is generated into, so that Luna supports an architecture it doesn't ship.

- **Given** an architecture pack (`architecture: <pack id>`), **then** it declares projects, references and folders, and maps each template's output to them; the same spec generates into that shape.
- **Given** the example `ports-and-adapters` pack, **then** a sample builds, its tests pass, and a project reference that breaks its own layering rule fails a generated architecture test.

### Story 14.13: Slots and library packs

- **Given** slots for packages, registrations, middleware, settings sections, compose services and health checks, **then** a library pack (example: Redis cache) adds them, two packs' contributions are ordered the same on every run, and removing the pack removes them. Later.

### Story 14.17: Packs from a URL

As a team, I want to import a pack from a web address, so that someone can try a pack without cloning anything.

- **Given** `source: https://host/path/acme-saga-1.2.0.zip` (a zip or tar.gz with `pack.yaml` at its root), **then** `apply` downloads it once into a cache outside the solution, checks it, and records the address, version and SHA-256 in the lock; later runs use the cache, also offline.
- **Given** `sha256:` in the spec or a lock entry, **when** the downloaded file differs, **then** the run stops before anything is written and names the pack.
- **Given** `packs pack <folder>`, **then** it writes that archive with its checksum, ready to put on any web server or release page.
- Only https; a file that holds anything that would run is refused; packs stay declarative.

### Story 14.14: Share packs from git

- **Given** `source: git+https://host/org/repo.git` with `ref: v1.4.0` and `path: acme` (plan 023), **then** the commit is resolved, cached outside the solution, recorded in the lock, used offline once cached, and a moved tag is caught by the hash. The developer's own git sign-in is used and never stored.

### Story 14.19: The life of a pack: build, version, publish, import, update

As a team, I want to build our core patterns as packs in their own repository, version them, publish them and import them by version in our services, so that a pack is a library like any other.

- **Given** a pack and its fixture specs, **then** `packs check` loads it, layers it over the built-in pack and renders each fixture, writing nothing.
- **Given** the previously published version, **then** `packs check --previous` says whether the change is major, minor or patch and refuses a version number too low for it.
- **Given** a service importing the pack by range from a NuGet feed, **then** a newer published version changes nothing until `packs update`, and `apply --locked` passes. Plan 024.

### Story 14.18: Packs from NuGet, S3 and Azure Blob Storage, with private sign-in

As a team, I want to keep packs wherever we keep things (a repo server, a NuGet feed, S3, Azure Blob
Storage), public or private, so that using our packs fits how we already share artifacts.

- **Given** `source: nuget:<id>` with `version` (exact or a range) and `feed` (address, nuget.config source
  name or folder), **then** the package's `architect-pack/` folder is the pack, and the lock records the
  exact version and the package's SHA-256; `packs pack --format nupkg` writes such a package.
- **Given** `source: s3://bucket/key` or `azblob://account/container/blob`, **then** the zip is fetched with
  the store's default credentials, pinned by SHA-256 and cached.
- **Given** a private store, **then** sign-in comes only from the environment (git credentials, nuget.config
  or a credential provider, AWS and Azure default chains, `ARCHITECT_LUNA_PACK_TOKEN_<HOST>` for https);
  the spec and the lock never hold a secret.
- **Given** a new kind of store, **then** it is one `IPackSource` class in `PackSourceRegistry`, documented.
- Plan 023. Asked for by Martin, 2026-12-23: "We shouldn't hard code it to git or something."

### Story 14.15: `packs new`, `packs test` and `packs check`

- **Given** `packs new acme --extends dotnet-api`, **then** a skeleton with one hook example, a fixture spec and a README is written; `packs test` renders fixtures against expected output (`--update` to accept); `packs check` checks ranges, ids and templates in strict mode. Exit codes fit CI.

### Story 14.16: Pack authoring guide, MCP tools and the skill

- **Given** the docs, **then** there is a pack authoring guide (concepts, `pack.yaml`, hooks, ownership, versions, testing) and a render-model reference; the MCP server and the Claude skill can list, add and update packs.

