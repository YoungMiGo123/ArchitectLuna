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
| 2.1 | Agent guide | A | done |
| 2.2 | JSON Schema, `validate` and `schema` | A | done |
| 2.3 | One surface for humans and agents | A | done |
| 2.4 | Claude skill: description to solution | A | done |
| 2.5 | Sample gallery covering every option | B | ready-for-dev |
| 2.6 | Detailed user guide and cookbook | B | ready-for-dev |
| 2.7 | Prove both flows from a fresh clone | A | done |

## Stories that have gone in

| Story | Commit | Date | Notes |
|---|---|---|---|
| Setup | `2f14455` | 2026-12-22 | Epic 2, stories 2.1–2.7, PRD addendum, plan 008 |
| 2.2 (Core) | `9835616` | 2026-12-22 | `SpecDefinition`, diagnostics, JSON Schema, `EndpointList` |
| 2.2, 2.3 | `d7feb25` | 2026-12-22 | `validate`, `plan`, `schema`, `spec init`, `--json`, exit codes, `--help` examples |
| 2.1 | `3b47be0` | 2026-12-22 | `AGENTS.md` Part 1, `guide`, `AGENTS.md`/`CLAUDE.md` in new solutions |
| 2.4 | `165af9b` | 2026-12-22 | `architect-luna` Claude skill |
| 2.7 + fixes | this record's commit | 2026-12-22 | Both flows proven; `handlersToWrite` and doc fixes from the agent run |

2.2 and 2.3 share one CLI commit: the validate/plan/apply output layer, diagnostics and exit
codes are one surface and didn't split into separately building commits.

## Story 2.7: proof from fresh clones

Both runs used fresh clones of `claude/project-thread-rykz5w` at `165af9b` with only the .NET 10
SDK installed.

- **Human flow (following `--help`):** `architect-luna --help` → `spec --help` → `spec init
  shop.yaml --solution ShopApi` → a misspelt key made `validate` exit 1 with
  `shop.yaml:22:9: features[0].entities[0]: unknown key ...` → fixed, `validate --endpoints`
  exit 0 (7 endpoints) → `plan` → `apply` (scaffold, 50 files, `AGENTS.md`/`CLAUDE.md` present) →
  `dotnet build` 0 warnings, 0 errors → `dotnet test` 3 test projects pass → added an `Email`
  field, `plan` showed `added: field Orders.Order.Email`, `apply`, build and tests green again.
- **Agent flow (through the skill):** a fresh Claude subagent got the skill and this request:
  "an API for a small physio clinic: patients, practitioners and appointments ... cancel an
  appointment with a reason, and look up a practitioner's appointments ... vertical slice with
  controllers". It found the CLI, read `guide`, wrote the spec, `validate --json` passed on the
  first round, `plan --json` (create, 115 files, 17 endpoints), `apply --json` (43 s), then
  `dotnet build` (0 warnings) and `dotnet test` (pass) using the commands in apply's `next`.
- **What the agent run taught us (fixed in this sprint):** bespoke commands/queries are generated
  as stubs that throw `NotImplementedException`, and nothing said so; validate/plan/apply now list
  them as `handlersToWrite` (JSON and human output), and the guide, skill and scaffolded
  `AGENTS.md` say plainly what works out of the box, that generated tests are smoke tests, how to
  model a state-changing command and an "X's Ys" query, and that there are no relationships or
  enums yet. `schema --output` prints the editor hint unwrapped.
- **Carried over (see `docs/ROADMAP.md`):** a spec key for a query's result shape (today the
  result record starts as the parameters), relationships/foreign keys, enums, read-only fields.

## Retrospective

Track A done 2026-12-22. Track B (2.5, 2.6) is recorded here when its thread reports.
