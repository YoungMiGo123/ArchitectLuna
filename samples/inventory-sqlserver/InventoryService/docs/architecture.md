# Architecture

Clean Architecture, dependency rule pointing inward:

- `src/InventoryService.Domain` — entities and the `BaseEntity` model; references nothing.
- `src/InventoryService.Application` — use cases: commands/queries, handlers, validators, mappings, the Result pattern, abstractions (`IUserContext`, `IDateTimeProvider`). Never references Api or Infrastructure. Each operation's Request/Response DTOs live in a `Contracts/` subfolder of its own slice (e.g. `Features/{Feature}/{Operation}/Contracts/`) — there is no separate Contracts project.
- `src/InventoryService.Infrastructure` — persistence and other technical implementations. References Application and Domain.
- `src/InventoryService.Api` — HTTP concerns only: endpoints, middleware, composition root. May reference the Application feature slices' Contracts types; never defines its own DTOs.

Dispatch: `mediator`. Persistence: `efcore-sqlserver`.

Startup stays small: `Program.cs` only calls `UseApiLogging`, `AddApi`, `AddApplication`,
`AddInfrastructure`, `UseApiMiddleware`, and `MapApiEndpoints` — details live behind those
extension methods. Handlers return `Result<T>`; endpoints translate failures to HTTP status
codes through `ResultHttpExtensions`.
