using LedgerService.Api;
using LedgerService.Api.Common;
using LedgerService.Application;
using LedgerService.Infrastructure;
using Wolverine;
using Wolverine.FluentValidation;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseApiLogging(builder.Configuration);

builder.Host.UseWolverine(opts =>
{
    opts.UseRuntimeCompilation();
    opts.ServiceLocationPolicy = JasperFx.CodeGeneration.Model.ServiceLocationPolicy.AlwaysAllowed;
    opts.Discovery.IncludeAssembly(typeof(ApplicationDependencyInjection).Assembly);
    opts.UseFluentValidation(RegistrationBehavior.ExplicitRegistration);
});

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
