// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/EventsApi.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../EventsApi.Api/EventsApi.Api.csproj")
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
