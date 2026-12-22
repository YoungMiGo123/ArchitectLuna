// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/CatalogService.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL in a container, published on localhost:25992 with the development password from
// appsettings.json (Parameters section). It is the same one docker-compose.yml and the Api's
// appsettings.Development.json use, so one connection string works for both. Data is kept in a Docker volume.
var databasePassword = builder.AddParameter("db-password", secret: true);
var databaseServer = builder.AddPostgres("postgres", password: databasePassword, port: 25992)
    .WithDataVolume();
var database = databaseServer.AddDatabase("catalogservice");

// Brings the schema up to date, then exits; the Api waits for it and never changes the schema itself.
var migrations = builder.AddDotnetProject("migrations", "../CatalogService.Migrations/CatalogService.Migrations.csproj")
    .WithReference(database, "Default")
    .WaitFor(database);

// The Api reads ConnectionStrings:Default; Aspire supplies it from the database above.
builder.AddDotnetProject("api", "../CatalogService.Api/CatalogService.Api.csproj")
    .WithReference(database, "Default")
    .WaitForCompletion(migrations)
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
