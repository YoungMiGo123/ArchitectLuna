// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/CatalogService.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL in a container, published on localhost:5432 with the development password from
// appsettings.json (Parameters section), so `dotnet ef`, `docker compose up db` and the Api's
// appsettings.Development.json all point at the same database. Data is kept in a Docker volume.
var databasePassword = builder.AddParameter("postgres-password", secret: true);
var databaseServer = builder.AddPostgres("postgres", password: databasePassword, port: 5432)
    .WithDataVolume();
var database = databaseServer.AddDatabase("catalogservice");

// The Api reads ConnectionStrings:Default; Aspire supplies it from the database above.
builder.AddDotnetProject("api", "../CatalogService.Api/CatalogService.Api.csproj")
    .WithReference(database, "Default")
    .WaitFor(database)
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
