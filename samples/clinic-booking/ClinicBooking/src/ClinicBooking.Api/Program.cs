using ClinicBooking.Api;
using ClinicBooking.Api.Common;
using ClinicBooking.Application;
using ClinicBooking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Host.UseApiLogging(builder.Configuration);

builder.Services
    .AddApi(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseApiMiddleware();
app.MapApiEndpoints();
app.MapDefaultEndpoints();

app.Run();

// Exposed for WebApplicationFactory<Program> in the Api test project.
public partial class Program { }
