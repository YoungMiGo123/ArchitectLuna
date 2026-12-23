# Plan 018: C# first: run, deploy, harden and extend, with language plumbing only

- **Status:** Proposed 2026-12-23 (Martin set the direction). Next sprint after Sprint 4: Sprint 5.
- **Complexity:** L (roadmap; each story that is L gets its own plan before it starts)
- **Replaces for now:** the order of work in [plan 016](016-reusable-modules-and-languages.md) and the
  template-packs design on branch `claude/project-thread-bupy9l` (both parked, not deleted)
- **Stories:** Epics 11, 12, 13 (new), Epic 6 and Epic 7 (existing), in
  `_bmad-output/planning-artifacts/epics.md`

## Direction

Martin, 2026-12-23: "For now I don't want to start with multiple languages. I just want the plumbing
that would be needed for adding that feature later. We need to be able to run a service end to end,
and get it deployed. We need to focus on making this perfect for c# and production ready and actually
using it in a day to day. Once its proven to work fully and can handle extending systems, markers etc.
then we can look at the multiple languages."

So the order is:

1. **Run and deploy** a generated service end to end (Epic 11).
2. **Production hardening** of what is generated (Epic 12).
3. **Extend existing solutions safely**: markers, hand-written code that survives, team overrides,
   upgrades (Epic 6, Epic 13, Epic 7).
4. **Use it day to day** on a real service, then decide on languages.

## Settling the two designs

Plan 016 (modules from a core repo, languages) and the template-packs design both waited on
Martin's decisions. Neither waits on anything now:

| Part | Where it goes |
|---|---|
| Second language, neutral type and rule names, language packs as programs (3.1–3.3, 3.7–3.11) | **Parked** until C# is proven |
| Modules from a core repo (Epic 5) | **Parked**; revisit after the day-to-day pilot |
| Markers for generated code (6.1–6.4) | **Scheduled**, Sprint 5 track C |
| Markers in every language (6.5) | Folded into plumbing: the marker writer takes the comment syntax as a setting (13.4) |
| Render every file, then write (packs design 3.4) | **Scheduled** as 13.1: a failing template no longer leaves a half-written solution |
| Template lookup by id, with a team override folder (packs design 3.3, 3.14) | **Scheduled** as 13.2: teams change generated code without forking the tool |
| One language seam behind which today's C# code sits (3.4, 3.5) | **Plumbing**, 13.4, Sprint 6: C# only, no second language, no behaviour change |
| Versions and upgrades (Epic 7) | **Scheduled** 7.1–7.5 in Sprint 6: needed to keep real solutions current |

The four decisions at the end of plan 016 and the six of the packs design are no longer needed for
anything scheduled. They come back with languages and modules.

## The default deploy path (chosen)

Every generated solution already has an Aspire AppHost, a Dockerfile and health probes. The default
builds on those:

- **Where it runs:** Azure Container Apps, with Azure Database for PostgreSQL (Flexible Server) or
  Azure SQL, and secrets in Key Vault. Chosen because the AppHost already describes the app and its
  database, and Aspire's `azd` support turns that into Container Apps and Bicep with no hand-written
  infrastructure. Inveropulse already runs on Azure.
- **How it gets there:** a generated **GitHub Actions** pipeline: build, fast tests, integration
  tests on a throwaway database, build and push the container image, run the database migration as
  its own step, then `azd deploy`. Sign-in to Azure by OpenID Connect, so no stored passwords.
  `ci: azure-devops` writes the same steps as an Azure DevOps pipeline instead; `ci: none` writes none.
- **Anywhere else:** the same container image runs on any host that runs containers (Kubernetes, a
  VM with Docker); the README says which environment variables it needs.
- **Migrations:** applied by the pipeline (an EF Core migration bundle), never at startup in
  production. `database.applyMode: on-startup` stays for local and test only.

Spec keys (names settled in story 11.4's plan): `deploy: azure-container-apps | none`,
`ci: github-actions | azure-devops | none`.

## Sprint 5 (three parallel tracks, one thread each)

| Track | Stories |
|---|---|
| A: Run and deploy | 11.1 integration tests on a real database, 11.2 migrations as a deploy step, 11.3 generated CI pipeline, 11.4 deploy to Azure Container Apps |
| B: Production hardening | 12.1 authentication and authorization, 12.2 rate limits, CORS and security headers, 12.3 optimistic concurrency and timeouts |
| C: Extend safely | 13.1 render every file, then write; 6.1 header on generated files; 6.2 record where each file came from; 6.3 markers tools understand; 6.4 warn before generated code is edited |

A and B both change the generated Api project and its samples: merge one, regenerate the samples on
top of it, then merge the other.

## Sprint 6 (proposed)

- **Upgrades:** 7.1–7.5 (record the version, rules and changelog, `upgrade`, steps for files written
  once, the first steps).
- **Extend:** 13.2 team template overrides, 13.3 extension points outside generated files.
- **Plumbing:** 13.4 one language seam for C#, comment syntax as a setting.
- **Prove it:** 11.5 deploy AutoWorkshop to a real Azure environment and tear it down (needs an
  Azure subscription from Martin), 12.4 observability checked end to end, 13.5 day-to-day pilot: one
  real service built and run with the tool.

## Invariant check

Core stays framework-free and the CLI a thin shell; every new output is a template plus a spec key;
an existing solution that doesn't set a new key is unchanged by `apply`, except where a story says so
in its pull request (for example a header added by 6.1).

## Outcome

Filled in when done.
