# Packs: change what ArchitectLuna generates

A **pack** is a folder with a `pack.yaml` and some [Scriban](https://github.com/scriban/scriban)
templates. With a pack a team can, without forking the tool:

- **replace** a built-in template by its id (for example every validator),
- **fill a hook**: insert lines at a named spot inside a built-in template (for example a trace span
  at the top of every handler), and
- **add files**: once for the solution, or once per feature, entity, command or query.

Packs hold templates and settings only. Nothing in a pack ever runs on your machine: the loader
refuses scripts, binaries and MSBuild files, and templates can only produce text. Design and
decisions: [plan 019](plans/019-packs-extensible-generation.md) and
[plan 020](plans/020-packs-foundation.md). The working example is
[`packs/examples/house-rules`](../packs/examples/house-rules).

## Your first pack in five minutes

1. Make a folder next to your spec, `packs/house-rules/`, with this `pack.yaml`:

   ```yaml
   id: acme/house-rules
   version: 1.0.0
   templates:
     - fill: handler.before-body
       path: templates/trace.sbn
     - id: acme/house-rules/audit
       path: templates/audit.cs.sbn
       for: entity
       output: "{{ layout.domain.path }}/Audit/{{ entity.name }}AuditEntry.cs"
   ```

2. Add the two templates:

   ```text
   # templates/trace.sbn  (a hook fill: whole lines, with their own indentation)
           // traced by acme: {{ handler_name }}

   # templates/audit.cs.sbn
   namespace {{ layout.domain.namespace }}.Audit;

   public sealed record {{ entity.name }}AuditEntry(Guid {{ entity.name }}Id, string Action, DateTimeOffset At);
   ```

3. Point the spec at it and apply:

   ```yaml
   packs:
     - source: ./packs/house-rules
   ```

   ```bash
   architect-luna plan solution.yaml     # lists the pack as new and every file it shapes
   architect-luna apply solution.yaml
   dotnet build <solution>
   ```

4. Change a template, run `apply` again, build. A folder pack is read fresh on every run, so there is
   no publish step while you prototype. `apply` says which pack changed and which files come from it.

## pack.yaml

```yaml
id: acme/house-rules        # lower-case letters, digits, '-', '.', '/'; not 'dotnet-api'
version: 1.2.0              # semantic version
description: What it does   # optional
engine: ">=1.0 <2.0"        # ArchitectLuna engine versions it works with (default: any)
extends:                    # the pack it builds on (default: dotnet-api, any version)
  id: dotnet-api
  version: ^1.0
options:                    # values a spec can set: options.<name> in templates
  auditLog: { type: boolean, default: true, description: Add audit entries }
  style: { type: string, values: [short, long], default: short }
templates:
  - override: shared/validator          # replace a public template by id
    path: templates/validator.sbn
  - fill: endpoint.metadata             # fill a public hook (several packs may fill one hook)
    path: templates/endpoint-metadata.sbn
  - id: acme/house-rules/audit-entry    # a new template: its id starts with the pack's id
    path: templates/audit-entry.cs.sbn
    for: entity                         # solution (default) | feature | entity | command | query
    when: options.auditLog              # optional; any Scriban expression
    output: "{{ layout.domain.path }}/Audit/{{ entity.name }}AuditEntry.cs"
    ownership: generated                # generated (default): rewritten every apply | once: written when missing, then yours
    public: true                        # default true: later packs may override this id
elements:                               # optional, read and checked; used from story 14.10 (pattern packs)
  schema: schema/elements.schema.json
```

Every key is checked: a typo is an error that names the file, the line and the field, often with a
"did you mean". Versions use npm/NuGet-style ranges: `^1.2`, `~1.2`, `>=1.0 <2.0`, `1.x`, `1.2.3`, `*`.

## What you can change

**Built-in templates** (override by id; a replacement sees the same variables as the original):

| Id | File |
|---|---|
| `mediator/handler`, `wolverine/handler` | each command and query handler |
| `mediator/message`, `wolverine/message` | each command and query record |
| `shared/validator` | each validator |
| `shared/command-endpoint`, `shared/query-endpoint` | each Minimal API endpoint |
| `shared/feature-controller` | each controller (apiStyle controllers) |
| `shared/record` | results, requests and responses |
| `shared/mappings` | request/response mappings |

The original text of each is in `src/ArchitectLuna.Templates/Templates/`; copy one as a start. The
variables are those of its render model (`src/ArchitectLuna.Templates/RenderModels/`), in snake_case.

**Hooks** (empty in the built-in pack; a fill is inserted as whole lines and sees the variables of the
template around it):

| Hook | Where |
|---|---|
| `handler.usings` | after the usings of every handler |
| `handler.members` | inside every handler class, before `Handle` |
| `handler.before-body` | inside `Handle`, before the `handler-body` region |
| `validator.rules` | inside every validator's constructor, after the generated rules |
| `endpoint.metadata` | in every Minimal API endpoint, before `.WithTags(...)` |
| `controller.attributes` | above every controller class |
| `mappings.members` | inside every mappings class |

Both adapters have the same hooks, so a pack works with Mediator and Wolverine alike. More of the
generated output (foundation files, persistence code, project files) becomes templates and hooks in
Sprint 6 (stories 14.5 to 14.9).

## Variables in files a pack adds

| Variable | What |
|---|---|
| `solution.name`, `.namespace`, `.adapter`, `.persistence`, `.architecture`, `.api_style`, `.api_version` | the spec's settings, named as the spec names them |
| `layout.api`, `layout.application`, `layout.domain`, `layout.infrastructure` | each project's `.path` and `.namespace` (in vertical-slice, several are the one Api project) |
| `options.<name>` | the pack's options, with the spec's values or the defaults |
| `feature` | for feature, entity, command and query scopes: `.name`, `.module`, `.path`, `.namespace`, `.entities`, `.commands`, `.queries` |
| `entity` | for `for: entity`: `.name`, `.fields` (each `.name`, `.type`, `.rules`, `.read_only`, `.references`, `.unique`, `.values`, `.default`) |
| `command`, `query` | for `for: command` / `for: query`: `.name`, `.kind`, `.entity_name`, `.fields` / `.params` |

Functions: `pascal`, `camel`, `kebab`, `snake`, `plural`, `hook "name"`, plus Scriban's own
(`string.upcase`, `array.size`, ...). `include "id"` includes any template by id, through the same
layers.

## Rules the engine enforces

- **Strict mode.** A misspelt variable or member in a pack template stops the run with the pack, the
  file, the line and the name, and the element it was rendering (for example `command CreateOrder in
  feature Orders`). **Nothing is written** when any template fails: `apply` renders every file in
  memory first.
- **Layers.** The built-in pack, then packs in spec order. The last override of an id wins; every
  fill of a hook is inserted, in order. Overriding or filling an id the base doesn't publish is an
  error that lists the public ids.
- **One owner per file.** A pack file on a path the built-in templates write, or two pack files on one
  path, stop the run. Override the template instead. Paths stay inside the solution and out of
  `.architect/`.
- Pack files are generated files like any other: protected regions survive, they are in the manifest,
  and removing the pack (or the element) removes them through the usual removal guard.

## Using packs from a spec

```yaml
packs:
  - ./packs/house-rules                    # shorthand: a folder, relative to the spec
  - source: /shared/packs/logging           # an absolute folder
  - source: https://packs.example.com/acme-saga-1.2.0.zip
    sha256: 0f355aee20b594127f19f20bd38e153fd4b008ae2e4b7b9120b5c4e580ddfab1
    options:
      auditLog: false
```

- **Folders** are read fresh every run (the prototype loop).
- **URLs** must be https (plain http only for `localhost`, for testing). The file is a `.zip` or
  `.tar.gz` with `pack.yaml` at its root or in its one top folder. It is downloaded once into a cache
  outside the solution (`~/.architect-luna/packs`, or `ARCHITECT_LUNA_PACK_CACHE`) and used from there,
  offline too. With `sha256:` the download must match; without it the lock pins the first download.
  A different file stops `apply` before anything is written.
- `generate` and the `add` commands use the packs the model lists, so the step-by-step workflow gets
  them too.

## The lock: `.architect/packs.lock`

`apply` writes it whenever a spec has packs: the id, version, source and content hash of each pack,
the built-in `dotnet-api` first (so a tool upgrade that changes the built-in templates shows up too),
and a URL pack's archive SHA-256. Commit it with the solution.

- `plan` and `apply` list each pack that is new, changed or removed since the lock, and the files it
  shapes.
- `apply --locked` (and `plan --locked`) is for CI: any difference stops the run (exit code 2,
  `packs-not-locked`).
- `architect-luna packs update [id]` accepts a change on purpose (it downloads a named URL pack again).
- `architect-luna packs list` shows each pack, what it overrides, fills and adds, and whether it
  matches the lock.

## Sharing a pack from a URL

```bash
architect-luna packs pack ./packs/house-rules --output ./dist
# Wrote ./dist/acme-house-rules-1.0.0.zip
# SHA-256: 0f355aee...
```

The zip is reproducible: the same folder always gives the same bytes and SHA-256. Put it on any web
server or release page, and give people the `source` and `sha256` lines. Git sources come in
Sprint 6 (story 14.14).

## Testing a pack

Until `packs test` arrives (story 14.15): keep a small spec next to the pack, run
`architect-luna plan --json` to see the files it shapes, `apply` into a scratch folder and
`dotnet build` it. The repo's own end-to-end test does exactly this for the example pack
(`tests/ArchitectLuna.EndToEnd.Tests/PackApplyEndToEndTests.cs`).
