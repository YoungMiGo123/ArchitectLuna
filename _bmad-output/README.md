# BMAD artifacts

This folder holds the planning and delivery record for ArchitectLuna, kept in the
[BMAD Method](https://github.com/bmad-code-org/BMAD-METHOD) layout (`_bmad-output/` is BMAD's
default output folder, so its workflows find these files if the BMAD tooling is installed later).

| What | Where |
|---|---|
| Product requirements for the current initiative | `planning-artifacts/prd.md` |
| Epics and their stories, with acceptance criteria | `planning-artifacts/epics.md` |
| **Sprint status** (one line per epic and story, the live tracker) | `implementation-artifacts/sprint-status.yaml` |
| Sprint record (goal, what landed, commits) | `implementation-artifacts/sprint-N.md` |
| Work merged between sprints | `implementation-artifacts/delivered-outside-sprints.md` |
| One file per story (story, acceptance criteria, tasks, dev record, change log) | `implementation-artifacts/{epic}-{story}-{slug}.md` |

## How work flows

1. **Plan**: requirements go in `prd.md`; they are broken into epics and stories in `epics.md`.
   Technical design for an L-sized change still lives in `docs/plans/NNN-*.md`, as
   `docs/workflow/feature-workflow.md` requires. The story files link to it.
2. **Sprint planning**: the stories picked for a sprint are listed in `sprint-status.yaml` and
   `sprint-N.md`.
3. **Per story**: create the story file (status `ready-for-dev`), set it to `in-progress` while
   building, `review` when the code and tests are done, and `done` once it is verified and
   committed. Fill the story's *Dev Agent Record* (files touched, tests, notes) and add the commit
   to the sprint record.
4. **Close the sprint**: every story `done`, the epic marked `done`, an optional retrospective in
   the sprint record.

Statuses used in `sprint-status.yaml`:

- Epics: `backlog` → `in-progress` → `done`
- Stories: `backlog` → `ready-for-dev` → `in-progress` → `review` → `done`
- Retrospectives: `optional` → `done`

## Direction

Since 2026-12-23: C# production ready first (run, deploy, harden, extend safely) and packs that make
generation extensible (C# only); other languages and business modules parked. See
`docs/plans/018-csharp-production-ready.md` and `docs/plans/019-packs-extensible-generation.md`.
