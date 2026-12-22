# Local development

The quickest way to run everything is the .NET Aspire app host:

```bash
dotnet run --project src/CatalogService.AppHost
```

It starts the database in a Docker container (Docker must be running), then the API with
`ConnectionStrings:Default` supplied by Aspire, then the Aspire dashboard (open the login link the
console prints). The database is published on the same localhost port as `docker compose up db`
and `appsettings.Development.json` use, so `dotnet ef` and a plain `dotnet run` reach it too.

Without Aspire:

```bash
dotnet build CatalogService.slnx        # or CatalogService.sln, whichever was generated
dotnet test
docker compose up db   # start just the database
dotnet run --project src/CatalogService.Api
```

Swagger UI is available at `/swagger` in Development; health probes at `/health/live`, `/health/ready` and `/health/startup` (Kubernetes manifest in `deploy/kubernetes/app.yaml`).

`docker compose up` runs the full stack (API + database when configured) as containers.
