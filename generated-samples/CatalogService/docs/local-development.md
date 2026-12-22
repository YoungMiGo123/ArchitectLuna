# Local development

The quickest way to run everything is the .NET Aspire app host:

```bash
dotnet run --project src/CatalogService.AppHost
```

It starts the database in a Docker container (Docker must be running), then `CatalogService.Migrations` to
bring the schema up to date, then the API with
`ConnectionStrings:Default` supplied by Aspire, then the Aspire dashboard (open the login link the
console prints). To open the database in a client, use the
connection string in `src/CatalogService.Api/appsettings.Development.json`.

Without Aspire:

```bash
dotnet build CatalogService.slnx        # or CatalogService.sln, whichever was generated
dotnet test
docker compose up -d db   # start just the database
dotnet run --project src/CatalogService.Migrations   # create or update its tables
dotnet run --project src/CatalogService.Api
```

Swagger UI is available at `/swagger` in Development; health probes at `/health/live`, `/health/ready` and `/health/startup`.

`docker compose up` runs the full stack (API + database when configured) as containers.
