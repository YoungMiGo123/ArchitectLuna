# Plan 024: Pattern packs, a pack's life, and real example packs

Status: done (2026-12-23). Stories 14.10 (pattern packs), 14.11 (mapping as a choice, as a pack),
part of 14.13 (packages and registrations), part of 14.15 (`packs check`), and 14.19 (the life of a
pack, new). Size: L (Core, generation, model schema, CLI verb).

## What was asked

Martin, 2026-12-23: "On the pack samples lets produce real examples of entire libraries like
implementing a chain of responsibility, saga pattern, and a few other useful things that we would use
in our framework", "Lets also setup inbox and outbox pattern along with it", and "We need a way for
packs to be built and imported okay ? And versioned. And it is important for us to be able to use that
module to generate code ... So it gives us true functionality to create core libraries separately.
Build them, and then import them". Earlier the same day: teams build their own patterns (saga, chain of
responsibility) and mapping as packs, and Luna generates code with them.

## Decisions

1. **Packs stay declarative** (plan 019, decision 1): templates, settings and JSON Schema. Every pattern
   here (saga runner, outbox dispatcher, inbox, sign-in, resilience, audit) is generated C#, so no pack
   needed code that runs during `apply`.
2. **Pack keys** are written `<pack id>/<name>` on the solution, a feature, an entity, a command or a
   query. The loader keeps any such key as JSON (with the line of every part) instead of calling it
   unknown; once the packs are loaded, `validate`, `plan` and `apply` check each key: its pack is listed,
   declares it, allows it on that element, and its JSON Schema (a subset, `ElementSchema`) accepts the
   value. Errors carry the spec line and a "did you mean". The model keeps each value as compact JSON
   under `extensions` (so model.yaml round-trips exactly), `plan` lists key changes, `spec export` writes
   them back.
3. **Templates per use**: `for: <key>` runs once per use, once per item of a list. Every pack template
   (overrides and fills too) sees `solution`, `layout` (with `tests`), `features` and the element being
   generated (`feature`, `command`/`query`/`operation`, `entity`), and has `ext <element> "<key>"`,
   `error "<message>"` and `handler_service "<name>"`.
4. **Handler services**: a new hook `handler.services` (one `Type name` per line) becomes constructor
   parameters and fields (Mediator) or `Handle` parameters (Wolverine). Invariant 5 (`HandlerBinding`
   injects at most one dependency) still holds for the binding; packs add their own.
5. **Wiring without editing Program.cs**: hooks `registrations.usings/services/app` render
   `PackRegistrations.cs` in the Api project, an ASP.NET Core `IHostingStartup` in the app's own assembly
   (run by default, in `WebApplicationFactory` tests too) plus an `IStartupFilter` for pipeline steps.
   Checked by experiment before choosing it; no scaffold-once file is touched, so a pack added to an
   existing solution wires itself.
6. **Packages**: `packages:` in pack.yaml (exact versions, a project, an optional `when`) go in one
   labelled ItemGroup per project file, rewritten every apply and removed with the pack; references the
   team made elsewhere in the file win.
7. **Versions**: `packs check --previous` compares two versions of a pack and refuses a number too low
   for the change (major: removed or narrowed keys, levels, options, option values, public template ids;
   minor: additions, changed defaults, changed schema, packages; patch: template text only). The rest of
   the life (pack, publish, import by range, lock, `packs update`) already existed (plans 020, 023).
8. **Byte-identical without packs**: the handler templates render exactly as before when nothing fills
   `handler.services` (golden corpus unchanged); `PackRegistrations.cs` and the package group exist only
   with packs. The built-in pack's version goes to 1.1.0 (new hooks and a template), so a solution with
   packs sees `dotnet-api` changed in its lock once.

## Steps (as done)

1. Spec: `SpecExtensions` (pack keys, YAML to JSON with positions), loader, `Extensions` on spec records
   and model elements, `SpecModelBuilder`, `SpecDiff`, `SpecExporter`/`SpecWriter`, JSON Schema
   `patternProperties`.
2. Packs: `elements.keys`, `packages`, `for: <key>` in `PackLoader`/`PackManifest`; `PackElements` and
   `ElementSchema`; checks in `SpecApplier.AssessPacks` and `ValidateCommand`.
3. Templates: `TemplateCatalog.Bind/Within`, element scopes, `ext`/`error`/`handler_service`,
   `Packages`, `RenderRegistrations`; `handler.services` in both handler templates;
   `Shared/PackRegistrations.cs.sbn`; `GenerationRunner` scopes and `PackPackages`.
4. `packs check` (`PackCheck`): load, layer, render fixtures, version rules.
5. Example packs, each with a README, a sample and a `prove.sh` that applies, builds, tests and runs it
   against Postgres: luna-chain, luna-saga, luna-messaging (outbox + inbox), luna-auth, luna-resilience,
   luna-audit, luna-mapster. `packs/samples/lifecycle/prove.sh` proves the life of a pack through a NuGet feed.
6. Tests: `PatternPackTests` (keys, schema errors, files per item, handler services for both adapters,
   registrations, packages, removal, export, every example sample spec renders, every bad spec is refused).

## Outcome

All seven packs proven against a running Api (see each README, "How it was proven"); the lifecycle
script passes. Fast suites green, golden corpus unchanged.

Gaps found while building the packs, left for later (each pack has a workaround):

- No per-item template inside a list item (luna-saga renders a saga's steps through 12 slot
  templates); a `for: <key>.<list>` scope would remove that.
- No per-action hook in controllers (luna-auth adds a convention that reads class-level attributes).
- Pack middleware runs ahead of the app's own (correlation id, request logging), so a 401 from
  luna-auth has no correlation id.
- CRUD GetById/GetAll bodies build results inline, so a mapping pack can't reach them (luna-mapster
  covers everything else).
- `solution.framework` isn't a template variable.
- `oneOf` reports the closest branch's errors, which can be the wrong branch for mixed types.
