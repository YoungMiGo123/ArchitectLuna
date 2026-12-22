# Sprint 1: One spec, whole solution

- **Dates:** started 2026-12-22
- **Goal:** one YAML spec file in, a whole building solution out, with one command, and safe
  re-apply when the spec changes (Epic 1, `planning-artifacts/epics.md`).
- **Branch:** `claude/project-thread-53o05h` (built on `claude/project-thread-bwt05f`)
- **Design:** `docs/plans/007-spec-file-apply.md`

## Sprint backlog

Order of work: 1.1 → 1.5, then 1.7, then 1.6 last so the sample solutions and end-to-end proof
run on Mediator. 1.7 was added on 2026-12-22 at Martin's decision to replace MediatR, whose
versions 13+ need a commercial licence that generated client projects would inherit.

| Story | Title | Status |
|---|---|---|
| 1.1 | Spec file format and loader | done |
| 1.2 | Spec turned into the Intent Model | done |
| 1.3 | `apply` builds a new solution from a spec | review |
| 1.4 | Re-apply a changed spec safely | review |
| 1.5 | Export a spec from an existing project | done |
| 1.6 | Prove it with two sample solutions, and document it | ready-for-dev |
| 1.7 | Replace MediatR with Mediator in generated solutions (added mid-sprint) | ready-for-dev |

## Stories that have gone in

| Story | Commit | Date | Notes |
|---|---|---|---|

## Retrospective

_Filled in when the sprint closes._
