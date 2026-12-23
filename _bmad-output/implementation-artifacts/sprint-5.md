# Sprint 5: Run it, deploy it, harden it, extend it safely

- **Status:** proposed 2026-12-23; starts after Sprint 4 (or alongside it, on Martin's word).
- **Goal:** a generated C# service runs end to end, deploys to Azure through its own pipeline, is
  hardened for real users, and can be changed without breaking hand-written code. Martin's direction:
  "focus on making this perfect for c# and production ready and actually using it in a day to day".
- **Design:** `docs/plans/018-csharp-production-ready.md`; packs: `docs/plans/019-packs-extensible-generation.md`.
  No second language this sprint.

## Tracks (one thread each, in parallel)

| Track | Stories | Touches |
|---|---|---|
| A: Run and deploy | 11.1 integration tests on a real database; 11.2 migrations as a deploy step; 11.3 generated CI pipeline; 11.4 deploy to Azure Container Apps | generated tests, AppHost, pipeline files, README |
| B: Production hardening | 12.1 authentication and authorization; 12.2 rate limits, CORS and security headers; 12.3 concurrency and timeouts | generated Api project, spec keys |
| C: Markers | 6.1 header on generated files; 6.2 record where each file came from (pack and template id too); 6.3 markers tools understand; 6.4 warn before generated code is edited | file headers, manifest, markers |
| D: Pack foundation | 14.1 golden output corpus; 13.1 render every file, then write; 14.2 pack manifest and loader; 14.3 template lookup by id, hooks and team overrides; 14.4 packs in the spec, a lock file and the local prototype loop; 14.17 packs from a URL | the engine (Core, template host), not the generated Api |

A and B both change the generated Api project and the samples: merge one, regenerate the samples on
top of it, then merge the other. C changes every generated file's header: merge it last, or
regenerate after it. D's golden corpus (14.1) merges first, so C and the others update it in their
own commits with a note saying why. 11.4, 12.1 and 14.3 are L: each writes its plan in `docs/plans/`
first (14.3 can start from plan 019).

## Sprint backlog

| Story | Title | Track | Status |
|---|---|---|---|
| 11.1 | Integration tests on a real database | A | ready-for-dev |
| 11.2 | Migrations as a deploy step | A | ready-for-dev |
| 11.3 | A generated CI pipeline | A | ready-for-dev |
| 11.4 | Deploy to Azure Container Apps | A | ready-for-dev |
| 12.1 | Authentication and authorization | B | ready-for-dev |
| 12.2 | Rate limits, CORS and security headers | B | ready-for-dev |
| 12.3 | Concurrency and timeouts | B | ready-for-dev |
| 6.1 | A header on every generated file | C | ready-for-dev |
| 6.2 | Record where each file came from | C | ready-for-dev |
| 6.3 | Markers that Git, reviews and coverage understand | C | ready-for-dev |
| 6.4 | Warn before generated code is edited | C | ready-for-dev |
| 14.1 | Golden output corpus | D | done |
| 13.1 | Render every file, then write | D | done |
| 14.2 | Pack manifest and loader | D | done |
| 14.3 | Template lookup by id, hooks and team overrides | D | done |
| 14.4 | Packs in the spec, a lock file and the local prototype loop | D | done |
| 14.17 | Packs from a URL | D | done |
| 14.14 | Share packs from git (pulled forward from Sprint 6) | D | done |
| 14.18 | Packs from NuGet, S3 and Azure Blob Storage, with private sign-in (added 2026-12-23, Martin) | D | done |

## Sprint 6 (proposed)

| Track | Stories |
|---|---|
| E: C# becomes the built-in pack | 14.5–14.9 (output unchanged; this is the language plumbing) |
| F: Build on top | 14.10 pattern packs (saga, chain of responsibility); 14.11 mapping as a choice; 14.12 architecture packs; 14.15 `packs new`/`test`/`check`; 14.16 guide, MCP and skill; 13.3 extension points |
| G: Upgrades and sharing | 7.1–7.5 versions and `upgrade` (14.14 git sources done early, with 14.18, in Sprint 5) |
| H: Prove it | 11.5 real Azure deploy and teardown; 12.4 observability end to end; 13.5 day-to-day pilot |

Later: 14.13 slots and library packs.

## Parked

Epic 3 (languages) and Epic 5 (modules from a core repo), until the pilot shows C# is proven.

## Stories that have gone in

| Story | Commit | Notes |
|---|---|---|
| 14.1 | 59c4d23 (PR #31) | Golden corpus: 3 sample specs × 40 combinations in `tests/golden/`, `update.sh`. Moved ahead of the rest of Sprint 5 at Martin's ask. |
| 13.1, 14.2, 14.3, 14.4, 14.17 | c9aa14f, ca4a058 (PR #31) | Plan 020. Pack manifest and loader, `TemplateCatalog` (ids, 7 hooks, overrides, added files, strict mode), `packs:` in the spec, lock with `--locked`, folder and URL sources with a cache, `packs list/update/pack`, MCP `list_packs`/`update_packs`, render before write. Example `packs/examples/house-rules`. |
| 14.10, 14.11, 14.19 (+ part of 14.13, 14.15) | PR to come (branch claude/project-thread-4770q9) | Plan 024, pulled forward at Martin's ask. Pack spec keys checked against the pack's schema, `for: <key>` templates, `handler.services`, `registrations.*` (PackRegistrations.cs), `packages:`, `packs check` with version rules. Seven example packs with proving samples: luna-chain, luna-saga, luna-messaging (outbox + inbox), luna-auth, luna-resilience, luna-audit, luna-mapster; the life of a pack proven through a NuGet feed. |
