# Local development

```bash
dotnet build CatalogService.slnx        # or CatalogService.sln, whichever was generated
dotnet test
dotnet run --project src/CatalogService.Api
```

Swagger UI is available at `/swagger` in Development; health probes at `/health/live`, `/health/ready` and `/health/startup` (Kubernetes manifest in `deploy/kubernetes/app.yaml`).

This solution needs a database. Easiest path:

```bash
docker compose up db   # start just the database
```

The Development connection string in `appsettings.Development.json` points at it.

`docker compose up` runs the full stack (API + database when configured).
