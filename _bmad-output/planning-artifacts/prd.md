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
