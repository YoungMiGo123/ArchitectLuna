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
| 1.3 | `apply` builds a new solution from a spec | done |
| 1.4 | Re-apply a changed spec safely | done |
| 1.5 | Export a spec from an existing project | done |
| 1.6 | Prove it with two sample solutions, and document it | done |
| 1.7 | Replace MediatR with Mediator in generated solutions (added mid-sprint) | done |

## Stories that have gone in

| Story | Commit | Date | Notes |
|---|---|---|---|
| Setup | `07de9a8` | 2026-12-22 | BMAD structure, PRD, Epic 1, plan 007 |
| 1.1, 1.2 | `cb897d2` | 2026-12-22 | Spec loader and spec-to-model builder |
| 1.3, 1.4 | `c82de92` | 2026-12-22 | `apply`, safe re-apply, pruning with backups, samples |
| 1.5 | `0ffafd9` | 2026-12-22 | `spec export`; Story 1.7 added to the sprint |
| 1.7, 1.6 | see the commit that closes this sprint | 2026-12-22 | Mediator replaces MediatR; E2E proof and docs |

## Retrospective

Closed 2026-12-22, all seven stories done.

- **Went well:** the spec reuses `ModelEditor` and `GenerationRunner`, so it added no second
  generation path; the two sample specs double as documentation and as the end-to-end proof.
- **Changed mid-sprint:** Story 1.7 (replace MediatR) was added at Martin's decision and done
  before 1.6, so the samples and end-to-end tests run on Mediator. GitHub Actions were paused at
  Martin's ask, so verification was local.
- **Carry over:** the full adapter × persistence end-to-end matrix wasn't re-run on Mediator in
  this sprint (targeted cells were); a .NET 11 build is still unverified; YamlDotNet advisory bump;
  spec JSON schema and UI support (see `docs/ROADMAP.md`).
