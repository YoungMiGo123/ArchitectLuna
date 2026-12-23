# Feature plans

Plan documents for **L-complexity** changes, written before implementation as required by
`docs/workflow/feature-workflow.md`. Create one by copying
`docs/workflow/templates/feature-plan.md` to `NNN-short-slug.md` (next sequential number,
zero-padded: `001-adapter-switch.md`, `002-clean-architecture-layout.md`, …).

Plans are living documents during implementation and a permanent record afterward: each ends with
an **Outcome** section describing what actually shipped and how it deviated from the plan. Do not
delete completed plans — they are the design history of the project.

| # | Plan | Status |
|---|---|---|
| 001 | [Production foundation + testing layer](001-production-foundation-and-testing-layer.md) | Done |
| 002 | [Pagination for generated GetAll queries](002-crud-getall-pagination.md) | Done |
| 003 | [Runnable persistence + schema init](003-runnable-persistence-and-schema-init.md) | Done |
| 004 | [Standard response envelope + Controller output](004-standard-response-envelope-and-controllers.md) | Done |
| 005 | [Generation quality, entity sync, and database readiness](005-generation-quality-and-db-readiness.md) | Implemented, full E2E matrix verification pending (see Outcome) |
| 006 | [Scaffold reliability, .sln/.slnx support, and route uniqueness](006-scaffold-reliability-and-route-uniqueness.md) | Done |
| 007 | [One spec file in, whole solution out (`apply`)](007-spec-file-apply.md) | Done |
| 008 | [AI-native CLI (one surface for humans and agents)](008-ai-native-cli.md) | Done |
| 009 | [MCP server](009-mcp-server.md) | Done |
| 010 | [One controller per resource, pipeline validation, Problem Details](010-resource-controllers-pipeline-validation-problem-details.md) | Done |
| 011 | [.NET Aspire AppHost and a runnable README in every solution](011-aspire-apphost-and-solution-readme.md) | Done |
| 012 | [Modules, split specs/models, grouped controllers, Wolverine at the DB level](012-modules-split-specs-wolverine-db.md) | Done |
| 013 | [DbContext factories, entity behaviour interfaces, always-formatted output](013-db-factory-entity-interfaces-formatting.md) | Done |
| 014 | [Close nine engine gaps](014-close-engine-gaps.md) | Done |
| 015 | [Migrations project and the RentalService gaps](015-migrations-project-and-rental-gaps.md) | Done |
| 016 | [Reusable modules from a core repo, in any language](016-reusable-modules-and-languages.md) | Parked (2026-12-23): C# comes first, see plan 018 |
| 017 | [Evolving a solution safely (the AutoWorkshop gaps)](017-evolving-a-solution-safely.md) | Done (gaps 6, 12, 13, 14 are stories 9.3, 9.12, 9.10, 9.11 for Sprint 4) |
| 018 | [C# first: run, deploy, harden and extend, with language plumbing only](018-csharp-production-ready.md) | Proposed (Sprint 5) |
| 019 | [Packs: extensible generation, C# only](019-packs-extensible-generation.md) ([background design](019-packs-background-design.md)) | Foundation done (plan 020); Sprint 6 next |
| 020 | [Packs foundation](020-packs-foundation.md) | Done (Sprint 5 track D) |
| 021 | [Filter lists by a link](021-filter-lists-by-link.md) | Done (Sprint 4 track A, story 9.3) |
| 022 | [No overlapping periods (`noOverlap`)](022-no-overlapping-periods.md) | Done (Sprint 4 track A, story 8.1) |
| 023 | [Packs from any store (pluggable pack sources)](023-pack-sources.md) | Done (stories 14.14, 14.18) |
