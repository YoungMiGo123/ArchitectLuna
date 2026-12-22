# Local development

```bash
dotnet build BillingService.slnx        # or BillingService.sln, whichever was generated
dotnet test
dotnet run --project src/BillingService.Api
```

Swagger UI is available at `/swagger` in Development; health checks at `/health`.

No external services required — persistence is in-process, so `dotnet run` is enough.

`docker compose up` runs the full stack (API + database when configured).
