# Local development

The quickest way to run everything is the .NET Aspire app host:

```bash
dotnet run --project src/MembershipService.AppHost
```

It starts the API and the Aspire dashboard (open the login link the console prints). No external
services are required: persistence is in-process.

Without Aspire:

```bash
dotnet build MembershipService.slnx        # or MembershipService.sln, whichever was generated
dotnet test
dotnet run --project src/MembershipService.Api
```

Swagger UI is available at `/swagger` in Development; health checks at `/health` and `/health/ready`.

`docker compose up` runs the full stack (API + database when configured) as containers.
