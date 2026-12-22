// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/InventoryService.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

// SQL Server in a container, published on localhost:1433 with the development password from
// appsettings.json (Parameters section), so `dotnet ef`, `docker compose up db` and the Api's
// appsettings.Development.json all point at the same database. Data is kept in a Docker volume.
var databasePassword = builder.AddParameter("sqlserver-password", secret: true);
var databaseServer = builder.AddSqlServer("sqlserver", password: databasePassword, port: 1433)
    .WithDataVolume();
var database = databaseServer.AddDatabase("InventoryService");

// The Api reads ConnectionStrings:Default; Aspire supplies it from the database above.
builder.AddDotnetProject("api", "../InventoryService.Api/InventoryService.Api.csproj")
    .WithReference(database, "Default")
    .WaitFor(database)
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
