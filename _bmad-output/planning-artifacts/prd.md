# PRD: One spec file in, whole solution out

- **Product:** ArchitectLuna (`architect-luna` CLI)
- **Initiative:** Epic 1, Sprint 1
- **Owner:** Martin (Inveropulse)
- **Date:** 2026-12-22
- **Status:** Approved for Sprint 1
- **Technical design:** `docs/plans/007-spec-file-apply.md`

## Problem

Building a solution with ArchitectLuna today takes a chain of commands: `new api`, then
`add feature`, `add entity` (with a `--field`/`--rule` flag per field), `add command`,
`add query`, and finally `generate`. The solution's shape lives only in that command history and
in `.architect/model.yaml`, which is an internal file full of synthesized CRUD operations that a
person shouldn't have to write by hand. There is no single, readable file that says "this is the
solution", and no way to change that file and have the solution follow.

## Goal

One spec file describes the whole solution: its scaffold options (adapter, persistence,
architecture, API style, framework, solution format, database apply mode) and its features,
entities, fields, validation rules and bespoke commands and queries. One command turns it into a
complete, building solution. Editing the spec and running the same command again brings the
solution up to date without losing hand-written code.

## Users

- Martin and the Inveropulse team, starting new client APIs (Standard Bank, Liberty and others)
  from a spec agreed in a diagnostic phase.
- AI agents that generate or edit a spec and need a deterministic, one-command build.

## Functional requirements

- **FR1** A YAML spec file format covering every option `new api` takes and every model element
  the `add` commands create (features, entities, fields with types and rules, bespoke commands
  with kind/fields/route, bespoke queries with params/route).
- **FR2** Field shorthand (`CustomerId: Guid`) for the common case, a long form
  (`name`/`type`/`rules`) when rules are needed.
- **FR3** Spec errors are reported all at once, with the file line and the path of the bad entry,
  before anything is written to disk. Unknown keys are errors, so typos never pass silently.
- **FR4** `architect-luna apply <spec>` scaffolds and generates a brand-new solution in one run.
- **FR5** Running `apply` again on a changed spec updates the existing solution: new features,
  entities, fields, rules, commands and queries are generated; protected (hand-edited) regions are
  kept, and changed regions are reported as today.
- **FR6** Scaffold-time settings that can't change after scaffolding (adapter, persistence,
  architecture, API style, framework, solution format, solution name) are checked on re-apply and
  rejected with a clear message instead of producing a half-converted solution.
- **FR7** Removing something from the spec (feature, entity, field, command, query) is refused by
  default with a list of what would go. With `--allow-removals`, generated files that are no
  longer produced are deleted; any such file with hand-edited code is first copied to
  `.architect/removed/` and reported.
- **FR8** `architect-luna spec export` writes a spec from an existing project's model, so projects
  built with the old command chain can switch to the spec workflow.
- **FR9** The same spec always produces the same model and the same files (deterministic).

## Non-functional requirements

- **NFR1** Reuse the existing pipeline: the spec is turned into the Intent Model through
  `ModelEditor`/`CrudSynthesizer`, and generation goes through `GenerationRunner`. No parallel
  generation path.
- **NFR2** All repo invariants hold (adapter parity, Core framework-free, adapters do no file
  I/O, protected regions survive).
- **NFR3** Proven by generating and building at least two sample solutions from spec files that
  exercise different adapter, persistence and architecture choices.

## Out of scope for Sprint 1

- Changing adapter/persistence/architecture of an existing solution (`adapter switch` is a
  separate roadmap item).
- UI support for editing a spec.
- Renames that keep identity (a rename is a removal plus an addition).

---

# PRD addendum: AI native, and easy to learn (Epic 2, Sprint 2)

- **Initiative:** Epic 2, Sprint 2
- **Date:** 2026-12-22
- **Status:** Approved for Sprint 2
- **Technical design:** `docs/plans/008-ai-native-cli.md` (tracks 2.1–2.4, 2.7)

## Problem

Sprint 1 made one spec file build a whole solution, but only someone who has read the README
and the two samples can write a spec with confidence. An AI agent asked to "build me an API
for invoices" has to guess the spec's rules, has no machine-readable contract to check its
spec against, and gets output written for a person to read. Martin's ask (2026-12-22): set it up
so it is AI native, with lots of samples, detailed enough to work around the tool, and so that
**a human or an agent can run it**.

## Goal

The same tool, the same spec and the same commands serve both. A person learns it from
`--help`, the samples and the guide; an agent learns it from `AGENTS.md`, `architect-luna guide`
and the JSON Schema, writes a spec from a plain-language description, checks it, previews it and
applies it, reading structured results and exit codes instead of scraping text.

## Functional requirements

- **FR10** An agent guide: `AGENTS.md` at the repo root explains how to *use* the tool (spec
  format, apply workflow, guardrails, how to verify output) as well as how to change it; the same
  guide ships inside the CLI (`architect-luna guide`); every generated solution gets its own
  `AGENTS.md`/`CLAUDE.md` saying how to work in a generated solution safely.
- **FR11** A JSON Schema for the spec, shipped in the repo and printable by the CLI, generated
  from the same definition the loader uses (so they cannot drift), giving editors autocomplete.
- **FR12** `architect-luna validate <spec>` checks a spec without writing anything; errors carry
  the line, column, path, a stable code and a suggestion where one exists.
- **FR13** `architect-luna plan <spec>` (also `apply --dry-run`) shows what `apply` would do:
  new solution or update, what is added/changed/removed, whether it would be refused and why,
  the HTTP endpoints, and the files it would create or delete. Nothing is written.
- **FR14** `--json` on `validate`, `plan` and `apply` prints one JSON result on stdout (all
  progress goes to stderr); exit codes are documented and stable (0 ok, 1 invalid spec,
  2 refused for safety, 3 failed while running, 64 bad command line). No command ever waits on
  a prompt when input is not a terminal.
- **FR15** `--help` on every command says what it does, with examples.
- **FR16** A Claude skill in the repo (`.claude/skills/architect-luna/`) turns a plain-language
  description into a spec, validates, previews and applies it, then builds and tests the result.
- **FR17** A sample gallery in `samples/` covering every spec option (track B).
- **FR18** A detailed user guide and cookbook in `docs/` for people (track B).

## Non-functional requirements

- **NFR4** One source of truth: the schema, the loader's allowed keys and option values, the
  guide's option tables and `--help` all come from (or are tested against) the same definitions.
- **NFR5** Proven from a fresh clone, once following `--help` as a person would, once as an
  agent would (plain-language request → spec through the skill → validate → apply → build).


---

# Initiative 3: Language-neutral core (multi-language readiness)

Status: planned (backlog). Stories: Epic 3 in `epics.md`. No implementation yet.

## Problem

ArchitectLuna is meant to generate all of the team's services, in C# today and later in Java,
Python, TypeScript and others. The spec format, the Intent Model, CRUD synthesis, route inference,
modules and validation are already language-neutral, but C# leaks into Core's vocabulary:

- field types are C# names (`Guid`, `long`, `DateTime?`) and CRUD's `Id` is hard-coded `Guid`;
- validation rules are FluentValidation expressions (`GreaterThan(0)`);
- `HandlerBinding.Body` is C# source; `ApiStyle`, `PersistenceProvider` and `ModelValidator`'s
  adapter list name .NET frameworks inside Core;
- `GenerationContext` speaks namespaces and .NET projects; protected regions assume `//` comments;
- all scaffolding (`dotnet new`, packages, Program.cs, Docker) lives in the .NET CLI.

## Goal

A Core that knows *what* a service is (modules, features, entities, fields, operations, routes,
rules, health, deployment) and nothing about *how* a language expresses it; each language is a
**language pack** that owns its types, naming, comment syntax, project layout, frameworks,
persistence providers and scaffolding. Adding Java must not change Core.

## Functional requirements

- **FR19** A neutral field-type vocabulary in specs and the model (`uuid`, `string`, `int32`,
  `int64`, `decimal`, `bool`, `date`, `datetime`, `time`, optional `?`), mapped per language. Existing
  C# names keep working as aliases.
- **FR20** A neutral validation-rule vocabulary (`required`, `minLength`, `maxLength`, `length`,
  `min`, `max`, `range`, `email`, `pattern`), rendered per language. Existing FluentValidation
  strings keep working for the C# pack.
- **FR21** A spec/model `language:` setting (default `csharp`) selecting the language pack; adapter,
  persistence and API style values are validated by that pack, not by Core.
- **FR22** A language-pack seam: one plug-in per language owning type mapping, naming, comment
  syntax, layer/project layout, adapters, persistence providers and scaffolding.
- **FR23** Every language pack produces the same HTTP surface (routes, envelope, status codes) and
  the same operational contract (health probes `/health/live|ready|startup`, container image) from the same spec, proven by a shared conformance suite.
- **FR24** Existing C# solutions and models keep working unchanged (model `schemaVersion` upgrade).

## Non-functional requirements

- **NFR6** Core references no language- or framework-specific package or name.
- **NFR7** A second language is proven end to end (one sample spec, build, HTTP-surface match)
  before the seam is called done.

---

# Initiative 4: Reusable modules from a core repo

Teams rebuild the same business modules in every solution. Keep them in one core repo and import them
by version. Design: `docs/plans/016-reusable-modules-and-languages.md`. Stories: Epic 5.

## Functional requirements

- **FR25** A module is a folder with a manifest (name, version, settings, dependencies, languages) and
  normal feature files.
- **FR26** A spec imports modules from git or a folder by version; a lock file makes it repeatable.
- **FR27** Modules can bring handler code and SQL per language and persistence provider.
- **FR28** A solution's entities can link to a module's, and can't change them.
- **FR29** Upgrading shows a plan first and keeps hand-written code.
- **FR30** Commands and MCP tools to add, list, update, create and test modules.
- **FR31** A module can be used as generated source or as a package.
- **FR36** A language pack can be a separate program (Epic 3, story 3.11).

## Non-functional requirements

- **NFR8** `apply` never runs code that comes with a module.
- **NFR9** A solution without modules is unchanged.

---

# Initiative 5: Markers for generated code

Nothing in a generated file says that Luna wrote it, so people and agents edit code that the next
`apply` replaces. Stories: Epic 6.

## Functional requirements

- **FR32** Every generated file says at the top what it is, where it comes from and what may be edited.
- **FR33** Any file can be traced to its place in the spec, and to its module and version.
- **FR34** Git, code review and coverage can tell generated code from hand-written code.
- **FR35** A check for pipelines fails when generated code was edited or is out of date.

## Non-functional requirements

- **NFR10** Markers hold nothing that changes between runs: no date, tool version or path.

---

# Initiative 6: Versions and upgrades

Solutions outlive the Luna version that made them. They need a known version and a safe way to a newer one.
Stories: Epic 7.

## Functional requirements

- **FR37** A solution records the Luna version it uses, and everyone who works on it gets that version.
- **FR38** The version number says what an upgrade can break, and a changelog says what to do.
- **FR39** An upgrade is its own step, shows its plan first and keeps hand-written code.
- **FR40** Upgrades also reach files that are written only once.
- **FR41** Upgrades cover packages, the .NET version, and the spec and model formats.
- **FR42** Each release is tested on solutions made by earlier ones.
- **FR43** The solutions that are behind can be listed.

## Non-functional requirements

- **NFR11** An upgrade never changes a database itself; the Migrations project does.
- **NFR12** A new default never changes an existing solution without its owner's choice.

---

# Initiative 7: Business rules in the spec

Stories: Epic 8.

## Functional requirements

- **FR44** A spec can say that periods of the same thing, such as bookings of a machine, never overlap.

# Initiative 8: C# production ready (direction set 2026-12-23)

Martin: "We need to focus on making this perfect for c# and production ready and actually using it in
a day to day. Once its proven to work fully and can handle extending systems, markers etc. then we can
look at the multiple languages." Initiatives 3 and 4 are parked until then; only the plumbing for
languages is built (FR57). Design: `docs/plans/018-csharp-production-ready.md`. Stories: Epics 11, 12, 13.

## Functional requirements

- **FR45** A generated solution has integration tests that run against a real database.
- **FR46** Database changes are applied by the pipeline before a deploy, never at startup in production.
- **FR47** A generated solution has a CI pipeline (GitHub Actions by default, Azure DevOps as an option) that builds, tests and publishes a container image.
- **FR48** A generated solution can be deployed to Azure Container Apps with a managed database and Key Vault, by the pipeline.
- **FR49** The container image runs on any container host, with its settings documented.
- **FR50** The spec can require authentication and per-operation authorization.
- **FR51** Generated services have rate limits, CORS, security headers and request limits by default.
- **FR52** Entities can use optimistic concurrency; requests have timeouts and shutdown is graceful.
- **FR53** Traces, metrics and logs reach a monitoring service from a deployed service.
- **FR54** `apply` writes nothing when any file fails to render.
- **FR55** A team can override built-in templates by id without forking the tool.
- **FR56** Custom code can live outside generated files.
- **FR57** The C# specifics sit behind one seam, so a language can be added later without reworking Core.

## Non-functional requirements

- An existing solution that sets none of the new keys is unchanged by `apply`, except where a story's pull request says so.
- No secrets in generated files or pipelines: OpenID Connect and Key Vault.

# Initiative 9: Packs: extensible generation (C# only)

Martin, 2026-12-23: "I want to be able to let the generation be extendable. I also want teams to be
able to setup like project templates that will define how their code should be generated." Design:
`docs/plans/019-packs-extensible-generation.md`. Stories: Epic 14.

## Functional requirements

- **FR58** A team can build a pack (templates, hooks, options, spec keys) without forking the tool.
- **FR59** A solution imports packs from a local folder, a URL or git, pinned in a lock file with a content hash.
- **FR66** A pack in a local folder is used as it is edited, so a team can prototype a pack and build with it without publishing it; CI can refuse any pack that differs from the lock.
- **FR60** A pack can add spec keys for a pattern (saga, chain of responsibility) and generate code for each use.
- **FR61** Mapping is a choice: the stock mapping by default, or a mapping pack.
- **FR62** An architecture pack defines the projects, folders and layering code is generated into.
- **FR63** Today's C# output is the built-in pack, byte for byte unchanged.
- **FR64** Pack authors can create, test and check packs with the CLI.
- **FR65** Packs can be listed, added and updated from the MCP server and the Claude skill.

## Non-functional requirements

- Packs carry no executable code; `apply` never runs code from a pack.
- Same spec, lock and tool version give the same files; a solution with no packs is unchanged.

