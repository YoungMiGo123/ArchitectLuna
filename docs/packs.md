# Packs: change what ArchitectLuna generates

A **pack** is a folder with a `pack.yaml` and some [Scriban](https://github.com/scriban/scriban)
templates. With a pack a team can, without forking the tool:

- **replace** a built-in template by its id (for example every validator),
- **fill a hook**: insert lines at a named spot inside a built-in template (for example a trace span
  at the top of every handler), and
- **add files**: once for the solution, or once per feature, entity, command or query.

Packs hold templates and settings only. Nothing in a pack ever runs on your machine: the loader
refuses scripts, binaries and MSBuild files, and templates can only produce text. A pack can live
in a folder next to the spec or wherever your team keeps things: a web server, a git repository, a
NuGet feed, Amazon S3 or Azure Blob Storage (*Using packs from a spec*). Design and decisions:
[plan 019](plans/019-packs-extensible-generation.md), [plan 020](plans/020-packs-foundation.md) and
[plan 023](plans/023-pack-sources.md). The working example is
[`packs/examples/house-rules`](../packs/examples/house-rules).

A pack can also **add its own keys to the spec**, so a whole pattern (a saga, an outbox, a chain of
responsibility, sign-in rules) is declared where it is used and generated from there, with its
packages and service wiring (*Pattern packs* below, [plan 024](plans/024-pattern-packs.md)). That
makes a pack a team's core library: built and versioned on its own, imported by every service.

## The life of a pack

A pack is a library like any other: it lives in its own repository, is built and tested there, gets
a semantic version, is published to a store, and is imported by version into the services that use
it. A service only moves to a new version when it says so. Proven end to end by
[`packs/samples/lifecycle/prove.sh`](../packs/samples/lifecycle/prove.sh).

1. **Write it in its own repository**, outside any service: `pack.yaml`, `templates/`, a JSON Schema
   for its spec keys, a README, and one or more fixture specs that use it (in a folder beside the
   pack, not inside it: a pack holds no scripts).
2. **Build and test it** with `architect-luna packs check ./acme-patterns --spec ./fixtures/orders.yaml`:
   the pack loads and layers over the built-in pack (every template parses, every id, hook and key it
   names exists), and each fixture spec validates and renders with it. Then `apply` a fixture into a
   scratch folder and `dotnet build`/`dotnet test` it, as the example packs' `prove.sh` scripts do.
3. **Version it** (`version:` in pack.yaml, semantic): `packs check --previous <the published version>`
   compares the two and refuses a number too low for the change:
   - **major**: something a spec or another pack uses was removed or narrowed (a spec key, a level a
     key may sit on, an option or option value, a public template id);
   - **minor**: something was added (a key, an option, a template, a package), a default changed, or
     the keys' schema changed (make it major if the schema now refuses a value it took before);
   - **patch**: only template text changed, which changes the generated code.

   ```bash
   architect-luna packs check ./acme-patterns --previous nuget:acme.patterns@1.0.0 --feed https://pkgs.example.com/nuget/v3/index.json
   # Since acme-patterns 1.0.0: a minor change.
   #   spec key acme-patterns/purpose was added
   # - version 1.0.1 is too low: after 1.0.0, a minor change needs 1.1.0 or later.
   ```
4. **Publish it**: `packs pack ./acme-patterns --format nupkg` and `dotnet nuget push` to any feed
   (Azure Artifacts, GitHub Packages, nuget.org, a folder); or `--format zip` for a web server, S3 or
   Azure Blob; or tag the git repository (*Sharing a pack*).
5. **Import it** in a service by version range: `packs: [{ source: nuget:acme.patterns, version: 1.*, feed: acme }]`.
   The first `apply` resolves the range and pins the exact version and its SHA-256 in
   `.architect/packs.lock` (commit it).
6. **Publish a new version**: every service stays on the version its lock pins, `apply --locked`
   passes in CI and its generated code doesn't change, until the service runs
   `architect-luna packs update acme-patterns` on purpose. The next `apply` then generates with the
   new version (and `plan` shows the files it changes first).

## Example packs

Real, documented packs in this repository, each with a sample service and a `prove.sh` that builds
and runs it against Postgres (see each README for what was proven):

| Pack | What it adds | Spec keys |
|---|---|---|
| [`luna-chain`](../packs/luna-chain) | chain of responsibility: an operation's ordered links run before its handler | `luna-chain/chain` (command, query) |
| [`luna-saga`](../packs/luna-saga) | orchestrated sagas: steps, compensation, state saved after each step, timeouts, resume after a crash | `luna-saga/sagas` (feature), `luna-saga/starts` (command) |
| [`luna-messaging`](../packs/luna-messaging) | transactional outbox and idempotent inbox, with a dispatcher, an HTTP transport and cleanup | `luna-messaging/events`, `luna-messaging/consumes` (feature), `luna-messaging/publishes` (command) |
| [`luna-auth`](../packs/luna-auth) | JWT bearer sign-in from an OIDC authority, named policies, per-operation access with defaults | `luna-auth/signin`, `luna-auth/policies` (solution), `luna-auth/default` (solution, feature, entity), `luna-auth/requires` (command, query) |
| [`luna-resilience`](../packs/luna-resilience) | typed HTTP clients with retries, timeouts and a circuit breaker each | `luna-resilience/clients` (solution), `luna-resilience/uses` (command, query) |
| [`luna-audit`](../packs/luna-audit) | an audit trail of entity changes in the same transaction, with a history endpoint | `luna-audit/audited` (entity) |
| [`luna-mapster`](../packs/luna-mapster) | request, response and result mapping through Mapster, same JSON | none (an option) |
| [`examples/house-rules`](../packs/examples/house-rules) | the small first example: an override, hook fills and added files | none |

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

## Pattern packs: your own spec keys

A pack can add keys to the spec, so a pattern is declared where it is used and generated from there
(story 14.10, [plan 024](plans/024-pattern-packs.md)). A key is written `<pack id>/<name>`:

```yaml
features:
  - name: Loans
    commands:
      - name: ApproveLoan
        kind: update
        luna-chain/chain: [CheckCreditLimit, CheckFraudScore]   # a key of the luna-chain pack
```

The pack declares each key, where it may be written, and a JSON Schema for its value:

```yaml
# pack.yaml
elements:
  schema: schema/elements.schema.json     # JSON Schema; each key points into it
  keys:
    chain:                                # the spec key luna-chain/chain
      on: [command, query]                # solution | feature | entity | command | query (one or a list)
      schema: "#/$defs/chain"
      description: The operation's links, in the order they run.
```

- `validate`, `plan` and `apply` check every pack key: it must belong to a pack in `packs:`, be one
  that pack declares, sit where the pack says, and match its schema. Errors name the spec line, with a
  "did you mean" for a misspelt key or value. The schema subset: `type`, `properties`, `required`,
  `additionalProperties`, `items`, `enum`, `const`, `pattern` (with `x-pattern-hint` for the message),
  `minLength`/`maxLength`, `minItems`/`maxItems`, `uniqueItems`, `minimum`/`maximum`, `oneOf`/`anyOf`
  and local `$ref`.
- The value is kept in `.architect/model.yaml` (as JSON under `extensions`), compared by `plan`
  ("luna-chain/chain on command Loans.ApproveLoan changed") and written back by `spec export`.
- A template `for: <key>` runs once per use of the key, and once per item when the value is a list:
  it sees `element` (the item or value), `element_index`, `element_key` and the element the key is on
  (`feature`, and `entity`, `command`, `query` or `operation`; the others are null). Its files are
  generated files: remove the key and they are removed through the removal guard.
- Any pack template can read a key with `ext <element> "<key>"`, which is null when the key isn't
  there: `{{ if ext command "luna-chain/chain" }}`. `command`, `query` and `entity` templates use it in
  `when:` to run only for elements that have the key.

## Packages, wiring and handler services

Generated code from a pack usually needs a library, a registration, or a service in the handler.

```yaml
packages:                                  # added to the generated projects on every apply
  - { id: Polly.Core, version: 8.5.2, project: infrastructure }   # api | application | domain | infrastructure
  - { id: Mapster, version: 7.4.0, project: application, when: options.mapster }
templates:
  - fill: registrations.services           # services and configuration are in scope
    path: templates/registrations.sbn
  - fill: handler.services                 # one "Type name" per line
    path: templates/handler-services.sbn
  - fill: handler.before-body
    path: templates/handler-before-body.sbn
```

- **Packages** go in one `<ItemGroup Label="architect-luna packs">` per project file, rewritten on
  every apply and removed when no pack asks for a package there. A package the project already
  references elsewhere is left out of it. Versions are exact: packs pin what they use. In a vertical
  slice every project is the Api project.
- **Registrations**: when a pack fills `registrations.services` (or `registrations.app`, request
  pipeline steps ahead of the app's own), the Api project gets `PackRegistrations.cs`, an ASP.NET Core
  hosting startup that registers them as the app starts, in `WebApplicationFactory` tests too. Program.cs
  is never edited. Use full type names (`global::Acme.Application.Features...`) or `registrations.usings`.
- **Handler services**: each line of a `handler.services` fill becomes a constructor parameter and a
  `_name` field (Mediator) or a `Handle` parameter (Wolverine). Refer to it with
  `{{ handler_service "name" }}`, which gives the right one for the adapter. In a bespoke handler the
  services sit in its `services` region: an untouched region gets them on the next apply; one you
  edited is kept, and apply names it as stale.
- `error "message"` stops the run with the pack, file and element: use it for a combination the pack
  doesn't support (`{{ if solution.persistence == "none" }}{{ error "luna-saga needs a database" }}{{ end }}`).

Every pack template (overrides and fills too) sees `solution`, `layout`, `features` (each with `path`
and `namespace` of its Application slice) and, while a command, query or controller is generated,
`feature` and `command`/`query`/`operation`. The worked example is
[`packs/luna-chain`](../packs/luna-chain).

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

A pack's `source` says where it comes from. A folder has no scheme; anything else starts with one,
and the scheme picks the store:

```yaml
packs:
  - ./packs/house-rules                    # shorthand: a folder, relative to the spec
  - source: /shared/packs/logging           # an absolute folder

  - source: https://packs.example.com/acme-saga-1.2.0.zip   # a zip or tar.gz on any web server
    sha256: 0f355aee20b594127f19f20bd38e153fd4b008ae2e4b7b9120b5c4e580ddfab1
    options:
      auditLog: false

  - source: git+https://github.com/acme/packs.git   # a git repository (also git+ssh://, git+file://)
    ref: v1.4.0                                     # a tag, branch or full commit (default: the default branch)
    path: packs/saga                                # the pack's folder in the repository

  - source: nuget:Acme.Packs.Audit          # a NuGet package
    version: 2.*                            # exact (2.1.0) or a range (2.*, [2.0,3.0)); default: the latest
    feed: acme                              # an address, a nuget.config source name, or a folder; default nuget.org

  - source: s3://acme-packs/team/house-rules-1.0.0.zip              # Amazon S3, or any S3-compatible store
  - source: azblob://acmepacks/packs/team/house-rules-1.0.0.zip     # Azure Blob Storage: account/container/blob
```

| Store | `source` | Also takes | The lock pins |
|---|---|---|---|
| Folder | `./path`, `../path`, `/abs/path` | `path` | nothing: read fresh every run (the prototype loop) |
| Web | `https://host/file.zip` (`.tar.gz` too) | `sha256`, `path` | the file's SHA-256 |
| Git | `git+https://host/org/repo.git`, `git+ssh://git@host/org/repo.git`, `git+file:///path` | `ref`, `path` | the commit |
| NuGet | `nuget:<package id>` | `version`, `feed`, `sha256`, `path` | the exact version and the package's SHA-256 |
| Amazon S3 | `s3://bucket/key` | `sha256`, `path` | the file's SHA-256 |
| Azure Blob Storage | `azblob://account/container/blob` | `sha256`, `path` | the file's SHA-256 |

- `path` is the pack's folder inside what is fetched: a repository, an archive with several packs, a
  package. Without it, `pack.yaml` is at the root (or in the one top folder of an archive). A NuGet
  package keeps its pack in `architect-pack/` (see *Sharing a pack*).
- A key a store doesn't take (`ref` on a NuGet pack, `sha256` on a folder) is an error that says
  which keys that store takes.
- **Remote packs are pinned and cached.** The first run resolves the request (a tag to a commit, a
  range to a version) and downloads the pack into a cache outside the solution
  (`~/.architect-luna/packs`, or `ARCHITECT_LUNA_PACK_CACHE`). The lock records exactly what it got.
  Later runs use exactly that, from the cache when it is there (offline too), even if the tag moved
  or a newer version came out, until `architect-luna packs update` moves the pin on purpose.
- With `sha256:` (or the lock's SHA-256) a downloaded file must match; a different file stops `apply`
  before anything is written.
- Web addresses must be https (plain http only for `localhost`, for testing); git sources are
  `git+https`, `git+ssh` or `git+file` (no other git transports).
- `generate` and the `add` commands use the packs the model lists, so the step-by-step workflow gets
  them too.

## Signing in to private stores

Sign-in never goes in the spec, so the spec (and the lock) can be committed and shared. Each store
uses its own standard credentials from the machine or the CI job:

| Store | Where the sign-in comes from |
|---|---|
| Web | `ARCHITECT_LUNA_PACK_TOKEN_<HOST>`: the host upper-cased with anything but letters and digits as `_` (`packs.acme.com` → `ARCHITECT_LUNA_PACK_TOKEN_PACKS_ACME_COM`). A bare token is sent as `Bearer <token>`; a value with a space (`Basic dXNlcjpwYXNz`, `token ghp_...`) is sent as it is. It goes only to that host, and only over https. |
| Git | Your own git sign-in: credential helpers (Git Credential Manager, `gh auth setup-git`), SSH keys and agents, or in CI a token in an `insteadOf` rule (`git config --global url."https://x-access-token:${TOKEN}@github.com/".insteadOf "https://github.com/"`). Git never prompts: a missing sign-in is an error. |
| NuGet | NuGet's own: `packageSourceCredentials` in a nuget.config next to the spec or above it, or in your user config (a password there can be `%ENV_VAR%`); `NuGetPackageSourceCredentials_<source name>`; or a credential provider (the Azure Artifacts provider, `VSS_NUGET_EXTERNAL_FEED_ENDPOINTS` in CI). Name the feed by its nuget.config source name to use that source's credentials. |
| Amazon S3 | The AWS SDK's default chain: `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`/`AWS_SESSION_TOKEN`, `AWS_PROFILE` and the shared config files (SSO too), web identity (GitHub OIDC), the ECS/EKS/EC2 role. Region from `AWS_REGION` or the profile (default us-east-1). With no sign-in at all, a public bucket is read anonymously. For an S3-compatible store (MinIO, Cloudflare R2, a local emulator) set `AWS_ENDPOINT_URL_S3` (or `AWS_ENDPOINT_URL`). |
| Azure Blob Storage | `AZURE_STORAGE_CONNECTION_STRING` (when it is for that account), else `AZURE_STORAGE_SAS_TOKEN`, else Azure's default chain (`AZURE_CLIENT_ID`/`AZURE_TENANT_ID`/`AZURE_CLIENT_SECRET`, workload identity, managed identity, `az login`, `azd auth login`, Visual Studio). With none, a public container is read anonymously. `ARCHITECT_LUNA_AZURE_BLOB_ENDPOINT` points at another endpoint (an emulator such as Azurite: `http://127.0.0.1:10000/devstoreaccount1`). |

When a private store refuses, the error says which sign-in it looked for.

## The lock: `.architect/packs.lock`

`apply` writes it whenever a spec has packs: for each pack its id, version, content hash and where it
came from (the source and the spec's `ref`, `version`, `feed` and `path`), what that resolved to (a
git commit, a NuGet version) and a downloaded file's SHA-256, the built-in `dotnet-api` first (so a
tool upgrade that changes the built-in templates shows up too). Commit it with the solution.

```json
{
  "id": "acme/saga",
  "version": "1.4.0",
  "source": "git+https://github.com/acme/packs.git",
  "contentHash": "sha256:58a9e8c7...",
  "ref": "v1.4.0",
  "path": "packs/saga",
  "resolved": "8e7bd2ba3771aed6ec239d86a3ecb4759f6f7cbf"
}
```

- `plan` and `apply` list each pack that is new, changed or removed since the lock, and the files it
  shapes.
- `apply --locked` (and `plan --locked`) is for CI: any difference stops the run (exit code 2,
  `packs-not-locked`).
- `architect-luna packs update [id]` accepts a change on purpose: it fetches the named packs again
  (a tag or branch to its current commit, a range to its newest version, a URL downloaded again).
- `architect-luna packs list` shows each pack, what it overrides, fills and adds, and whether it
  matches the lock.

## Sharing a pack

```bash
architect-luna packs pack ./packs/house-rules --output ./dist
# Wrote ./dist/acme-house-rules-1.0.0.zip
# SHA-256: 0f355aee...

architect-luna packs pack ./packs/house-rules --format nupkg --output ./dist
# Wrote ./dist/acme.house-rules.1.0.0.nupkg   (the pack in architect-pack/; --package-id to choose the id)
```

- **A zip** goes anywhere a file can: a web server, a release page, an S3 bucket
  (`aws s3 cp`), an Azure Blob container (`az storage blob upload`). The zip is reproducible: the
  same folder always gives the same bytes and SHA-256. Give people the `source` and `sha256` lines.
- **A NuGet package** goes on any feed: `dotnet nuget push ./dist/acme.house-rules.1.0.0.nupkg
  --source <feed>` (nuget.org, Azure Artifacts, GitHub Packages, a folder feed). Then
  `source: nuget:acme.house-rules` with `version` and `feed`.
- **A git repository** needs no packing: push the pack folder, tag a release, and reference it with
  `ref` and `path`. One repository can hold many packs, each in its own folder.

## Adding a pack source

A store is one class. Implement `IPackSource` (`src/ArchitectLuna.PackSources/IPackSource.cs`) and add
it to `PackSourceRegistry.Default`:

```csharp
public sealed class ArtifactoryPackSource : IPackSource
{
    public string Name => "artifactory";                                  // messages and the cache folder
    public IReadOnlyCollection<string> Settings { get; } = new[] { "sha256" };   // spec keys it takes (path is always taken)
    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) == "artifactory";

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken)
    {
        // Read request.Source (and Ref/Version/Feed); sign in from the environment, never the spec.
        // request.Locked is the lock's entry for this request: fetch exactly what it resolved to.
        byte[] zip = ...;
        return new PackFetch.Archive(zip) { Resolved = "the exact version, if there is one" };
        // or new PackFetch.Directory(folder) for a folder on disk, or new PackFetch.Failed("why, and what to do").
    }
}
```

`PackResolver` does the rest the same way for every store: it refuses spec keys the store doesn't
take, uses the cache when the lock (or `sha256`) pins a file, checks the SHA-256, unpacks the archive
safely (no paths outside it, no links, nothing that would run), applies `path`, loads and checks the
pack, and writes the lock entry. A source only fetches. Add a test beside
`tests/ArchitectLuna.Template.Tests/Packs/PackSourceTests.cs` (the `MemoryStore` there is a complete
example) and a row to the tables above.

## Testing pack sources

`PackSourceTests` proves the folder, web, git and NuGet sources against real local servers and
repositories (a git repository on disk; a NuGet folder feed; a NuGet v3 feed over http that needs a
sign-in from nuget.config; a web server that needs a token). The S3 and Azure Blob tests run when an
emulator is there, and skip themselves otherwise:

```bash
docker run -d -p 9090:9090 adobe/s3mock
docker run -d -p 10000:10000 mcr.microsoft.com/azure-storage/azurite azurite-blob --blobHost 0.0.0.0 --skipApiVersionCheck --loose
export LUNA_TEST_S3_ENDPOINT=http://127.0.0.1:9090
export LUNA_TEST_AZURITE="DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;"
export LUNA_TEST_REAL_SERVICES=1    # also try github.com, a public S3 bucket and nuget.org (needs the network)
dotnet test tests/ArchitectLuna.Template.Tests --filter PackSourceTests
```

CI (`.github/workflows/ci.yml`) starts both emulators for the fast tests.

## Testing a pack

`architect-luna packs check <folder> --spec <fixture.yaml>` (repeat `--spec` for more fixtures, add
`--json` for CI) loads the pack, layers it over the built-in pack, and validates and renders each
fixture with it in memory, without writing anything: the fast loop. Then `apply` a fixture into a
scratch folder and `dotnet build` and `dotnet test` it, and run it: each example pack's
`packs/samples/<pack>/prove.sh` does exactly that, with the HTTP checks that prove the pattern. In
this repository `PatternPackTests` renders every example pack's sample specs on each test run, and
`PackApplyEndToEndTests` builds the house-rules example.
