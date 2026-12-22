# Local development

```bash
dotnet build MembershipService.slnx        # or MembershipService.sln, whichever was generated
dotnet test
dotnet run --project src/MembershipService.Api
```

Swagger UI is available at `/swagger` in Development; health checks at `/health`.

No external services required — persistence is in-process, so `dotnet run` is enough.

`docker compose up` runs the full stack (API + database when configured).
