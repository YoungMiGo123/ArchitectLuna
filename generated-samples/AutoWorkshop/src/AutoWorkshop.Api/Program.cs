using AutoWorkshop.Api;
using AutoWorkshop.Api.Common;
using AutoWorkshop.Application;
using AutoWorkshop.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiTelemetry();
builder.Host.UseApiLogging(builder.Configuration);

builder.Services
    .AddApi(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseApiMiddleware();
app.MapApiEndpoints();

app.Run();

// Exposed for WebApplicationFactory<Program> in the Api test project.
public partial class Program { }
