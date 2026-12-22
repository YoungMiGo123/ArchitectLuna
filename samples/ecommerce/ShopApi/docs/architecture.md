# Architecture

Vertical slice architecture: one Api project, one folder per feature/operation under
`src/ShopApi.Api/Features` — each slice holds its Request/Command/Result/Response,
handler, validator, mappings, and endpoint. Cross-cutting foundation code lives under `Common/`.

Dispatch: `mediator`. Persistence: `efcore-sqlserver`.

Startup stays small: `Program.cs` only calls `UseApiLogging`, `AddApi`, `AddApplication`,
`AddInfrastructure`, `UseApiMiddleware`, and `MapApiEndpoints` — details live behind those
extension methods. Handlers return `Result<T>`; endpoints translate failures to HTTP status
codes through `ResultHttpExtensions`.
