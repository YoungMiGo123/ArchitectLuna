# Story 14.19: The life of a pack: build, version, publish, import, update

Status: done

## Acceptance Criteria

- **Given** a pack in its own repository with fixture specs, **then** `packs check` loads it, layers it over the built-in pack and renders each fixture, without writing anything.
- **Given** the version published before, **then** `packs check --previous` says whether the change is major, minor or patch and refuses a version number too low for it.
- **Given** a service importing the pack from a NuGet feed by range, **then** a newer published version changes nothing until `packs update`, and `apply --locked` passes.

## Dev Notes

- Martin, 2026-12-23: "We need a way for packs to be built and imported okay ? And versioned ... create core libraries separately. Build them, and then import them."

## Dev Agent Record

### Completion Notes

`packs check` (`PackCheck`), lifecycle section at the top of `docs/packs.md`, proven by `packs/samples/lifecycle/prove.sh` (folder NuGet feed, luna-chain 1.0.0 then 1.1.0 with a new key, 1.0.1 refused).

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Added and done (plan 024) |
