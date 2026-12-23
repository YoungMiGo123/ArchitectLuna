# Plan 020: Packs foundation (Sprint 5, track D)

- **Status:** Done 2026-12-23.
- **Complexity:** L (changes under `ArchitectLuna.Core/Generation/`, the template host, the spec and the model).
- **Builds on:** [plan 019](019-packs-extensible-generation.md) (what packs are for and the choices already made)
  and its [background design](019-packs-background-design.md).
- **Stories:** 14.1 golden corpus, 13.1 render every file then write, 14.2 pack manifest and loader,
  14.3 template lookup by id with hooks and team overrides, 14.4 packs in the spec with a lock file and the
  local prototype loop, 14.17 packs from a URL.

## Summary

A team writes a pack: a folder with `pack.yaml` and Scriban templates. The spec points at it
(`packs: [{ source: ../packs/acme }]`, or an https address of a zipped pack). `apply` loads the pack,
lets its templates replace built-in ones by id, fill named hooks inside built-in templates, and add
new files once per solution, feature, entity, command or query. `.architect/packs.lock` pins each
pack's version and content hash; `apply` and `plan` say which pack changed and which files come
from it. Packs hold templates and settings only, never code that runs. With no `packs:`, output is
byte for byte what it was (golden corpus).

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core/Packs/` (new) | `pack.yaml` model and loader, versions and ranges, content hash, lock file, archive pack/unpack (zip, tar.gz) with the "nothing that runs" check |
| `ArchitectLuna.Core/Spec`, `Model`, `Yaml` | `packs:` in the spec, schema and `spec export`; `ArchitectModel.Packs` (left out of `model.yaml` when empty) |
| `ArchitectLuna.Core/Generation` | `GeneratedFile.Packs` (which packs shaped a file) and `WriteOnce`; render errors name the template and the element |
| `ArchitectLuna.Templates` | `TemplateCatalog` (layers by id, hooks, `include`, strict mode for pack text), the built-in `dotnet-api` pack's ids and hooks, `PackFileRenderer` for files a pack adds |
| Built-in `.sbn` templates | Empty hooks at the documented points; output unchanged |
| Adapters | Take the catalog (default: built-in only) instead of reading embedded templates directly |
| `ArchitectLuna.Cli` | Pack sources (folder, URL with cache), `apply`/`plan` reporting, `--locked`, `packs list`, `packs update`, `packs pack`; renders everything before the first write when creating a solution |
| `ArchitectLuna.Mcp` | `packs_list` tool; `apply`/`plan` results carry pack changes |

## Design decisions

1. **pack.yaml** (keys checked, errors name file and field):
   ```yaml
   id: acme/house-rules          # lower-case, a-z 0-9 - . /
   version: 1.0.0                # semantic version
   description: Acme's conventions
   engine: ">=1.0 <2.0"          # engine versions it works with (optional, default any)
   extends: { id: dotnet-api, version: "^1.0" }   # optional, default dotnet-api
   options:                      # values the spec can set, shown to templates as options.<name>
     auditing: { type: boolean, default: true }
   templates:
     - override: shared/validator          # replace a public template by id
       path: templates/validator.sbn
     - fill: handler.members               # fill a public hook
       path: templates/handler-members.sbn
     - id: acme/house-rules/audit-log      # a new file
       path: templates/audit-log.cs.sbn
       for: entity                         # solution | feature | entity | command | query
       when: options.auditing              # optional Scriban expression
       output: "{{ layout.domain.path }}/Audit/{{ entity.name }}AuditLog.cs"
       ownership: generated                # generated (rewritten each apply) | once (written when missing)
       public: true                        # later packs may override it
   elements: { schema: schema/elements.schema.json }   # read and checked; used from story 14.10
   ```
2. **Built-in ids.** Templates: `mediator/handler`, `mediator/message`, `wolverine/handler`,
   `wolverine/message`, `shared/validator`, `shared/command-endpoint`, `shared/query-endpoint`,
   `shared/feature-controller`, `shared/record`, `shared/mappings`. Hooks (empty in the built-in pack):
   `handler.usings`, `handler.members`, `handler.before-body`, `validator.rules`, `endpoint.metadata`,
   `controller.attributes`, `mappings.members`. All public. A fill is inserted as whole lines where the
   hook stands; it sees the same variables as the template around it.
3. **Layers.** Built-in, then packs in spec order. The last layer that overrides an id wins; fills of one
   hook from several packs are all inserted, in spec order; `include "id"` resolves through the same
   layers. Overriding or filling an id the base doesn't publish fails at load, listing the public ids.
   Two packs (or a pack and the built-in pack) writing one path stop the run before anything is written.
4. **Strict mode** for pack text: an unknown variable fails with pack, template file, line and name.
   Built-in templates keep today's lenient mode, so their output can't change.
5. **Variables for added files:** `solution` (name, namespace, adapter, persistence, architecture,
   api_style, api_version), `layout` (api, application, domain, infrastructure: path and namespace),
   `options`, and per scope `feature` (name, module, path, namespace, entities, commands, queries),
   `entity` (name, fields), `command`/`query` (name, kind, entity, fields/params). Same names as the
   spec, in snake_case. Paths must stay inside the solution.
6. **Model:** `packs:` from the spec is saved in `model.yaml` (source relative to the solution root), so
   `generate` and `add` use the same packs. Omitted when empty.
7. **Lock:** `.architect/packs.lock`, JSON, written by `apply` only when the spec has packs. Entries for
   `dotnet-api` and each pack: id, version, source, content hash (SHA-256 over sorted paths and
   LF-normalised file text), and for a URL the archive's SHA-256. `apply` and `plan` compare with it and
   report added, removed and changed packs with the files each one shapes. `--locked` (CI) stops when
   anything differs; `packs update` rewrites the lock on purpose.
8. **Local folders** are read fresh on every run (the prototype loop: edit, `apply`, build; no publish).
9. **URLs:** https only (plain http only for `localhost`/loopback, for local testing). A `.zip` or
   `.tar.gz` with `pack.yaml` at its root (or in its one top folder) is downloaded once to a cache outside
   the solution (`ARCHITECT_LUNA_PACK_CACHE`, default `~/.architect-luna/packs`) and used from there,
   offline too. `sha256:` in the spec or the lock must match, else the run stops before writing.
   Archives with executables, scripts, links or paths outside the folder are refused. `packs pack
   <folder>` writes a reproducible zip and its `.sha256`.
10. **Render first (13.1):** `apply` renders every file in memory before it scaffolds or writes; a
    failing template names the template and the feature/entity/operation, and nothing is written.

## Invariant check

- Core stays framework-free (no Scriban, no HTTP); adapters still return `GeneratedFile`s; only
  `FileWriter` writes generated files; protected regions, the manifest and the removal guard apply to
  pack files too; packs carry no executable code; adapter parity holds (shared templates and hooks
  serve both adapters); no `packs:` means identical output (golden corpus).

## Steps

1. Golden corpus (14.1). 2. Render errors with context, render before scaffold (13.1). 3. Core packs
model, loader, versions, hash, lock, archive (14.2). 4. Catalog, hooks, overrides, added files, strict
mode (14.3). 5. Spec/model/schema/export, sources, lock, reporting, `--locked`, `packs` commands, MCP
(14.4). 6. URL source, cache, `packs pack` (14.17). 7. Example pack, docs, tracking.

## Test plan

Core: manifest errors, ranges, hashes, lock round trip, archive safety. Template: overrides, hooks,
strict errors, added files per scope, path conflicts, corpus unchanged. CLI: apply with a folder pack,
edit and re-apply (changes reported), `--locked`, URL pack from a local server, checksum mismatch,
nothing written on a failing template. Manual: the example pack applied from a folder and a URL, and
the solution built.

## Out of scope

Git sources (14.14), pack spec keys (14.10), mapping and architecture packs (14.11, 14.12), moving the
C#-built files into templates (14.5–14.9), `packs new/test/check` (14.15).

## Outcome (fill in at delivery)

Delivered as planned, all six stories. What came out differently or on top:

- Template ids are `folder/name` of the built-in files (`shared/validator`), not `dotnet-api/...`; the
  built-in pack's id is in the lock instead.
- Pack text is also strict about members (`entity.nme`), not only variables. An included template's
  error names the included file.
- Which packs shaped a file is tracked on `GeneratedFile.Packs`; `plan`/`apply` list those files per
  changed pack, which answers "which files change because of it" without diffing against disk (that
  `dotnet format` rewrites).
- `ownership: once` (the background design's `scaffold-once`) is in; `merge-regions` waits for a need.
- Any `scheme://` source is treated as an address; only https (or http on loopback) is downloaded.
- Verified: fast suites Core 286, Template 759 (+2 failing on master before this change, track C),
  MCP 26; E2E: the example pack applied with Mediator + in-memory + Clean Architecture and Wolverine +
  EF Core Postgres + vertical slice builds with 0 errors; the same pack zipped, served on localhost,
  applied from its URL, re-applied offline from the cache, and refused with a wrong SHA-256.
