# luna-mapster: mapping through Mapster

Mapping as a choice (story 14.11). Without this pack, ArchitectLuna writes every mapping by hand:
`new CreateBookCommand(request.Title, request.Isbn, ...)`. With it, the same methods map through
[Mapster](https://github.com/MapsterMapper/Mapster) and one compiled `TypeAdapterConfig`:

```csharp
public static CreateBookCommand ToCommand(this CreateBookRequest request) =>
    request.Adapt<CreateBookCommand>(MappingConfig.Instance);
```

The method names and signatures stay the same, so every endpoint, controller and handler compiles
unchanged, and the API answers with the same JSON, byte for byte (`prove.sh` compares the two).

**Use it when** your team maps with Mapster already, or wants mapping rules (trimming, renaming,
computed members, value objects) written once as configuration instead of edited into each method.
Stay with the stock mapping when the hand-written constructor calls are all you need: they have no
dependency and are checked by the compiler.

## Switch it on

```yaml
packs:
  - source: ../packs/luna-mapster        # or a zip, git, NuGet, S3 or Azure Blob source (docs/packs.md)
    options:
      projection: mapster                # the default; see Options
```

Run `architect-luna apply`. Take it out of `packs:` and apply again to go back to the stock mapping:
the pack's files and the Mapster package go (tried on the sample: it builds with no warnings). A
`MappingRules.cs` you edited stays, listed as a leftover, and still uses Mapster: move your rules or
delete it.

## Options

| Option | Values | What |
|---|---|---|
| `projection` | `mapster` (default), `stock` | How each entity result's `Projection` (the expression EF Core turns into SQL) is built. `mapster`: from the same configuration, so a rule in `MappingRules` shapes queries too. `stock`: the hand-written `entity => new XResult(entity.Id, ...)`, for the leanest SQL (see *Queries*). |

## Spec keys

None, on purpose. The pack changes how *every* request, result and response is mapped, not one
element, and the shape of the contract is already in the spec (`fields`, `returns`). Renaming or
hiding a member is a change to the API's contract, not to its mapping; a rule that maps a member
differently goes in `MappingRules.cs`, where Mapster's own API says more than a YAML key could.
`validate` rejects any `luna-mapster/...` key with "It adds no spec keys".

## What it generates

| File | Ownership | What |
|---|---|---|
| `<Application>/Features/.../<Op>/<Op>Mappings.cs` | generated (overrides `shared/mappings`) | `ToCommand`/`ToResponse` through `Adapt`, and `<Op>MappingsRegister : IRegister` declaring the pairs. An update's id comes from the route: the register ignores `Id` and `ToCommand` sets it with `with { Id = id }`. The `mappings.members` hook is still there. |
| `<Application>/Features/.../<Op>/<Op>Result.cs` | generated (overrides `shared/record`) | For a result that is an entity's fields: `From(entity)` through `Adapt`, `Projection` built by Mapster (or the stock one), and `<Op>ResultRegister` declaring the entity-to-result pair. Every other record (requests, responses, other results) is exactly the stock record. |
| `<Application>/Common/Mapping/MappingConfig.cs` | generated | The one `TypeAdapterConfig`: scans the assembly for `IRegister`s, applies `MappingRules`, sets `RequireDestinationMemberSource`, compiles (and compiles the projections). `MappingConfig.Projection<TSource, TDestination>()` gives a translatable expression. |
| `<Application>/Common/Mapping/MappingRules.cs` | **once** (yours) | Your own rules, applied after the generated ones. |
| `<Api>/PackRegistrations.cs` (fill of `registrations.services`) | generated | Registers `TypeAdapterConfig` (building it, so a mapping mistake stops the app at startup) and `MapsterMapper.IMapper` over it. |
| `tests/<Solution>.Api.Tests/MappingConfigTests.cs` | generated | Builds a fresh configuration: a broken mapping fails `dotnet test` too. |

`<Application>` is `layout.application.path`: the Application project in clean architecture, the
Api project in a vertical slice.

## Packages

`Mapster` 10.0.16 (MIT; net8.0 to net10.0) in the Application project (the Api project in a vertical
slice). `IMapper` and `Mapper` come with it; `Mapster.DependencyInjection` isn't needed.

## How a mapping mistake shows up

Every destination member must have a source member of the same name
(`RequireDestinationMemberSource`). A pair that breaks that, such as a rule of yours that maps a request
to a response, throws as the configuration is built:

```text
Unhandled exception. Mapster.CompileException: Error while compiling
source=Bookshop.Application.Features.Branches.CreateBranch.Contracts.CreateBranchRequest
destination=Bookshop.Application.Features.Books.GetBookById.Contracts.GetBookByIdResponse
```

That happens as the app starts (the registration builds it) and in `MappingConfigTests`, never as a
silent default in a response.

## Your own rules

```csharp
internal static class MappingRules
{
    public static void Apply(TypeAdapterConfig config)
    {
        // ForType adds to a generated pair; NewConfig would start it again from nothing.
        config.ForType<CreateBookRequest, CreateBookCommand>()
            .Map(command => command.Title, request => request.Title.Trim());
    }
}
```

A rule on a response's pair changes the JSON, and one on an entity-to-result pair changes queries too
(with `projection: mapster`): do either on purpose. An `IRegister` class of your own anywhere in the
project is picked up as well. In your own code, map with `x.Adapt<T>(MappingConfig.Instance)` or an
injected `IMapper`; plain `x.Adapt<T>()` uses Mapster's global settings, which this pack leaves alone.

## Queries

`XResult.Projection` (and `query.ProjectToType<XResult>(MappingConfig.Instance)`) is translated by EF
Core: the query reads only the result's columns. Mapster guards each nullable member, so the SQL wraps
those columns in a `CASE` that changes nothing (from the sample's `SearchBooks`, on PostgreSQL):

```sql
SELECT b."Id", b."Title", b."Isbn", b."AuthorId", b."PriceCents", b."Pages", CASE
    WHEN b."Rating" IS NOT NULL THEN b."Rating"
END, ..., b."InPrint", b."Format", CASE
    WHEN b."DiscontinuedAt" IS NOT NULL THEN b."DiscontinuedAt"
END
FROM "Books" AS b
WHERE b."Format" = @format AND b."PriceCents" <= @maxPriceCents
ORDER BY b."Title"
```

Choose `projection: stock` for plain column lists.

## Limits

- Mapster maps by member name, which is how the generator names things, so no generated pair needs a
  rule. A member you rename by hand needs one.
- The generated CRUD handlers (GetById, GetAll) build their results in a generated `handler-body`
  region with `new XResult(entity.Id, ...)`; the engine writes that code, so it stays as it is. Your
  bespoke handlers that use `XResult.From(entity)` or `XResult.Projection` go through Mapster.
- The generated mappings use the static configuration, not an injected `IMapper`: the endpoints call
  `ToCommand`/`ToResponse` as extension methods, and those keep their stock signatures.
- The test goes into `tests/<Solution>.Api.Tests`, the test project every generated solution has.
- Works with both adapters, both architectures, both API styles and every persistence (mapping needs
  no database).

## How it was proven

`packs/samples/luna-mapster/prove.sh` (bookshop.yaml: three features, every field type the generator
has, an update, an action and a query with `returns:`):

1. applies the spec with the pack and without it, writes the three bespoke handlers in both, builds
   (no warnings) and runs `dotnet test` on both;
2. migrates two PostgreSQL databases, runs both APIs, sends both the same 26 requests (create, get,
   list, update, the bespoke operations, a 404, two 400s and a 409), checks the answers, and compares
   the two runs: status, `Location`, `Content-Type` and body identical, byte for byte;
3. shows the SearchBooks SQL and checks it reads only the result's columns;
4. breaks a mapping and checks that `MappingConfigTests` and the app's startup both fail;
5. applies, builds and tests Wolverine, vertical slice, controllers, all three together,
   `projection: stock` and in-memory persistence, each with no more warnings than without the pack.

`bad-key.yaml` and `bad-option.yaml` show the errors `validate` gives for a key and an option value
the pack doesn't have.
