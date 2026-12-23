# Sprint 5: Run it, deploy it, harden it, extend it safely

- **Status:** proposed 2026-12-23; starts after Sprint 4 (or alongside it, on Martin's word).
- **Goal:** a generated C# service runs end to end, deploys to Azure through its own pipeline, is
  hardened for real users, and can be changed without breaking hand-written code. Martin's direction:
  "focus on making this perfect for c# and production ready and actually using it in a day to day".
- **Design:** `docs/plans/018-csharp-production-ready.md`. No second language this sprint.

## Tracks (one thread each, in parallel)

| Track | Stories | Touches |
|---|---|---|
| A: Run and deploy | 11.1 integration tests on a real database; 11.2 migrations as a deploy step; 11.3 generated CI pipeline; 11.4 deploy to Azure Container Apps | generated tests, AppHost, pipeline files, README |
| B: Production hardening | 12.1 authentication and authorization; 12.2 rate limits, CORS and security headers; 12.3 concurrency and timeouts | generated Api project, spec keys |
| C: Extend safely | 13.1 render every file, then write; 6.1 header on generated files; 6.2 record where each file came from; 6.3 markers tools understand; 6.4 warn before generated code is edited | the writer, manifest, markers |

A and B both change the generated Api project and the samples: merge one, regenerate the samples on
top of it, then merge the other. C changes every generated file's header: merge it last, or
regenerate after it. 11.4 and 12.1 are L: each writes its plan in `docs/plans/` first.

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
| 13.1 | Render every file, then write | C | ready-for-dev |
| 6.1 | A header on every generated file | C | ready-for-dev |
| 6.2 | Record where each file came from | C | ready-for-dev |
| 6.3 | Markers that Git, reviews and coverage understand | C | ready-for-dev |
| 6.4 | Warn before generated code is edited | C | ready-for-dev |

## Sprint 6 (proposed)

Upgrades 7.1–7.5; 13.2 team template overrides; 13.3 extension points; 13.4 one language seam for C#
(plumbing only); 11.5 deploy AutoWorkshop for real and tear it down (needs an Azure subscription);
12.4 observability end to end; 13.5 day-to-day pilot on a real service.

## Parked

Epic 3 (languages) and Epic 5 (modules from a core repo), until the pilot shows C# is proven.

## Stories that have gone in

| Story | Commit | Notes |
|---|---|---|
