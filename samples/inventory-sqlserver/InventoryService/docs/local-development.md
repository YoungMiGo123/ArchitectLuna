# Local development

The quickest way to run everything is the .NET Aspire app host:

```bash
dotnet run --project src/InventoryService.AppHost
```

It starts the database in a Docker container (Docker must be running), then the API with
`ConnectionStrings:Default` supplied by Aspire, then the Aspire dashboard (open the login link the
console prints). The database is published on the same localhost port as `docker compose up db`
and `appsettings.Development.json` use, so `dotnet ef` and a plain `dotnet run` reach it too.

Without Aspire:

```bash
dotnet build InventoryService.slnx        # or InventoryService.sln, whichever was generated
dotnet test
docker compose up db   # start just the database
dotnet run --project src/InventoryService.Api
```

Swagger UI is available at `/swagger` in Development; health checks at `/health` and `/health/ready`.

`docker compose up` runs the full stack (API + database when configured) as containers.
