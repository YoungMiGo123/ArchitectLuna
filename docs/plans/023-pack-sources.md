# Plan 023: Packs from any store (pluggable pack sources)

- **Status:** Done 2026-12-23.
- **Complexity:** L (a new project, the spec and model shape (`PackSpec`, `PackReference`), the lock).
- **Builds on:** [plan 020](020-packs-foundation.md) (folders and https zips, the lock, the cache).
- **Stories:** 14.14 share packs from git (pulled forward from Sprint 6), 14.18 packs from NuGet, S3 and
  Azure Blob Storage, with private sign-in (new).
- **Asked for by Martin (2026-12-23):** "It needs to be able to download it from a repo server or nuget
  store or s3 or azure blob storage. Doesn't really matter. We shouldn't hard code it to git or something."

## Summary

A team keeps its packs wherever it keeps things. After this change a spec's `packs:` entry can point at
a folder, an https address, a git repository, a NuGet feed, Amazon S3 or Azure Blob Storage, public or
private, through one pluggable source layer. Every remote pack is pinned in `.architect/packs.lock` to
an exact commit, package version or SHA-256, and cached outside the solution, so the same spec and lock
always give the same files, offline too. Sign-in never goes in the spec. A new store is one class.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `PackSpec` and `PackReference` gain `ref`, `version`, `feed`, `path`; `PackLockEntry` gains the same request fields plus `resolved`; `PackArchive.Extract` takes a subfolder and reads plain tar (git archive); the spec definition, loader, writer and JSON Schema learn the new keys. No store client in Core. |
| `ArchitectLuna.PackSources` (new) | `IPackSource`, `PackSourceRegistry`, `PackResolver` (pin, cache, check, unpack, load), `PackCache`, `PackNupkg`; sources: folder, https, git, NuGet, S3, Azure Blob. Holds NuGet.Protocol/Packaging/Credentials, AWSSDK.S3, Azure.Storage.Blobs, Azure.Identity. |
| `ArchitectLuna.Cli` | `Packs/PackSources.cs` removed (moved into the new project); `PackSet` resolves through `PackResolver` and rebases folder feeds; `packs pack --format nupkg --package-id`; lock fields in `--json` output and `packs list`. |
| `ArchitectLuna.Templates`, adapters, persistence | Unaffected: packs arrive as before, as loaded folders. |
| `ArchitectLuna.Mcp` | Unaffected in code (it calls the same CLI services); its results carry the new lock fields. |
| Tests | `Template.Tests/Packs/PackSourceTests.cs` (24 tests), updated `PackApplyTests`, `PackCoreTests`. |
| Docs / CI | `docs/packs.md` (sources, sign-in, lock, sharing, adding a source, testing), guide, README, AGENTS.md, ARCHITECTURE, ROADMAP; `ci.yml` starts S3 and Azurite emulators for the fast tests. |

## Design decisions

1. **The source's scheme picks the store** (`https://`, `git+https://`, `nuget:`, `s3://`, `azblob://`;
   no scheme is a folder). One string reads well in a shorthand list and matches how pip, npm and
   terraform name sources. Rejected: a `type:` field (redundant with the address, and easy to contradict).
2. **Store-specific values are plain keys** (`ref` for git, `version` and `feed` for NuGet, `path` for
   all), validated per store: a key a store doesn't take is an error naming the keys it does take.
   Rejected: query strings or fragments in the address (`#ref&path=`), harder to read and to validate.
3. **A source only fetches.** It returns an archive (bytes), a folder, or a failure, plus what it
   resolved to. `PackResolver` does pinning, caching, checksum checks, safe unpacking, `path`, loading and
   the lock entry the same way for every store, so the safety rules can't drift between stores.
4. **Pins live in the lock, keyed by the request** (source + ref/version/feed/path). A git ref resolves
   to a commit, a NuGet range to an exact version; downloads are pinned by SHA-256. Later runs fetch
   exactly the pin, from the cache when there (offline), until `packs update`. A moved tag or a newer
   package therefore never changes a build silently. Rejected: re-resolving on every run and failing on
   change (needs the network on every run, and breaks CI for an upstream tag move).
5. **Sign-in only from the environment, through each store's own chain**: git's credential helpers and
   SSH (via the git CLI, never prompting), nuget.config credentials and credential providers (via
   NuGet's own libraries), AWS and Azure default credentials, and a per-host
   `ARCHITECT_LUNA_PACK_TOKEN_<HOST>` for plain https (sent only to that host, only over https). With no
   sign-in, public S3 buckets and Azure containers are read anonymously.
6. **Git through the git CLI**, not a library: it brings every credential helper, SSH and proxy setting
   the person already has. Fetches are shallow into a bare cache repository; the tree comes out with
   `git archive` and goes through the same archive checks as any download. `ext::` transports and hooks
   are off; only `git+https`, `git+ssh`, `git+file` (and `git+http` on loopback for tests).
7. **NuGet packages hold the pack in `architect-pack/`**, and `packs pack --format nupkg` writes that
   (package type `ArchitectLunaPack`). Only that folder is unpacked, so the rest of a package (nuspec,
   OPC parts) is never read as pack files.
8. **Store clients live in their own project**, so Core stays free of HTTP, cloud and NuGet clients
   (invariant 2's spirit), and the CLI is the one place that wires stores in.

## Invariant check

- [x] Adapter parity preserved: generation is untouched; packs reach both adapters as before.
- [x] Core stays framework-free: no store clients in Core; only data shapes and archive reading.
- [x] Adapters do no file I/O: unaffected.
- [x] Protected regions survive regeneration: unaffected.
- [x] `HandlerBinding` single-dependency cap respected: unaffected.
- [x] Template gotchas: no templates changed. Packs still carry no executable code (the loader and the
  archive checks run for every store); a spec without packs is byte-identical (golden corpus green).

## Steps (as done)

1. Core shapes: `PackSpec`/`PackReference`/`PackLockEntry` fields, `SameRequest`, `Describe`; spec keys
   in `SpecDefinition`, loader, writer, schema (`schema/` refreshed). Verify: Core tests, schema test.
2. `PackArchive.Extract(bytes, destination, subfolder)` and plain tar. Verify: `PackCoreTests`.
3. `ArchitectLuna.PackSources`: contract, registry, resolver, cache; folder and https sources (moved from
   the CLI, plus the token). Verify: existing URL tests pass through the new resolver.
4. Git, NuGet, S3, Azure Blob sources; `PackNupkg`. Verify: `PackSourceTests`.
5. CLI wiring (`PackSet`, `PackOperations`, `packs pack --format nupkg`, JSON output). Verify: manual
   `apply` of a git pack and a NuGet pack, `--locked` offline, `packs update` after a tag move.
6. Docs, guide, CI emulators, BMAD tracking.

## Test plan

- `PackSourceTests` (Template.Tests): scheme → store; unknown store and wrong keys refused; a new store as
  one class (`MemoryStore`); https token per host and the hint when refused; `path` inside an archive
  (and refused outside it); git tag → commit, moved tag stays pinned, no ref, commit as ref, offline from
  the cache, missing folder, unreachable repo, `ext::` refused; NuGet folder feed range → version, pin,
  exact means exact, offline; NuGet v3 feed over http with Basic sign-in from nuget.config (`%ENV%`
  password) and refused with a wrong one; `packs pack --format nupkg`; spec → model → lock → spec export
  round trip; lock fields and change detection.
- Emulators (run when `LUNA_TEST_S3_ENDPOINT` / `LUNA_TEST_AZURITE` are set; CI starts both): S3 with the
  default AWS credentials (adobe/s3mock); Azure Blob with a connection string, a SAS token, and refused
  with neither (Azurite).
- Real services (run when `LUNA_TEST_REAL_SERVICES=1`): git and an https zip from github.com, a public
  AWS S3 bucket read anonymously, a nuget.org package resolved and downloaded (refused as not a pack).
- Generated output: unchanged (golden corpus); no E2E matrix axis needed.

## Out of scope

- Signature checking of packs (NuGet package signing, git tag signatures): the SHA-256 and commit pins
  give integrity, not authorship. Later if teams ask.
- Other stores (Artifactory generic repositories, GCS, OCI registries): one `IPackSource` each when needed.
- Real cloud accounts in CI: S3 and Azure Blob are proven against emulators (and S3 anonymously
  against real AWS); private sign-in against real AWS and Azure needs Martin's accounts.

## Outcome

Shipped as planned. Deviations: Azure's token credentials refuse plain http, so with an http endpoint (an
emulator) the Azure source skips the default credential chain and uses the connection string or SAS.
The real Azure endpoint could not be reached from the build sandbox, so Azure is proven against Azurite
only; S3 against s3mock and, anonymously, against real AWS. `packs update` re-resolves pins, which is
how a team moves a tag or a range on purpose.
