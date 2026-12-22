# Sprint 2: AI native, and easy to learn

- **Dates:** started 2026-12-22
- **Goal:** a person or an AI agent can run ArchitectLuna with equal ease: an agent guide, a JSON
  Schema, one CLI surface with `--json` and stable exit codes, a Claude skill, lots of samples
  and a detailed user guide (Epic 2, `planning-artifacts/epics.md`). Martin's ask: "set this up
  so that it's AI native ... It should work such that a human or agent should be able to run it".
- **Design:** `docs/plans/008-ai-native-cli.md` (track A)

## Tracks

Two threads work in parallel and merge at the end.

- **Track A, AI-native surface** (stories 2.1–2.4, 2.7). Branch `claude/project-thread-rykz5w`,
  built on `claude/project-thread-53o05h` (Sprint 1). Owns this tracking.
- **Track B, samples and human docs** (stories 2.5, 2.6). Its own branch; works in `samples/` and
  `docs/` and doesn't touch these tracking files. Its results are recorded here when reported.

## Sprint backlog

| Story | Title | Track | Status |
|---|---|---|---|
| 2.1 | Agent guide | A | ready-for-dev |
| 2.2 | JSON Schema, `validate` and `schema` | A | ready-for-dev |
| 2.3 | One surface for humans and agents | A | ready-for-dev |
| 2.4 | Claude skill: description to solution | A | ready-for-dev |
| 2.5 | Sample gallery covering every option | B | ready-for-dev |
| 2.6 | Detailed user guide and cookbook | B | ready-for-dev |
| 2.7 | Prove both flows from a fresh clone | A | ready-for-dev |

## Stories that have gone in

| Story | Commit | Date | Notes |
|---|---|---|---|

## Retrospective

Not yet.
