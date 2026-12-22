// Starts everything this API needs to run locally, plus the Aspire dashboard:
//   dotnet run --project src/PricingGateway.AppHost
// Written once by ArchitectLuna; yours to extend (caches, queues, other services).
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../PricingGateway.Api/PricingGateway.Api.csproj")
    .WithHttpHealthCheck("/health/ready")
    .WithExternalHttpEndpoints();

builder.Build().Run();
