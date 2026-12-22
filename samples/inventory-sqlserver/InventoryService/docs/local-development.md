# Local development

```bash
dotnet build InventoryService.slnx        # or InventoryService.sln, whichever was generated
dotnet test
dotnet run --project src/InventoryService.Api
```

Swagger UI is available at `/swagger` in Development; health checks at `/health`.

This solution needs a database. Easiest path:

```bash
docker compose up db   # start just the database
```

The Development connection string in `appsettings.Development.json` points at it.

`docker compose up` runs the full stack (API + database when configured).
