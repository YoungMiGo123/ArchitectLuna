// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/CatalogService.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL in a container, published on localhost:5432. Aspire makes up the password and keeps
// it in this project's user secrets, so none is written here; the dashboard shows the connection
// string. Data is kept in a Docker volume.
var databaseServer = builder.AddPostgres("postgres", port: 5432)
    .WithDataVolume();
var database = databaseServer.AddDatabase("catalogservice");

// The Api reads ConnectionStrings:Default; Aspire supplies it from the database above.
builder.AddDotnetProject("api", "../CatalogService.Api/CatalogService.Api.csproj")
    .WithReference(database, "Default")
    .WaitFor(database)
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
