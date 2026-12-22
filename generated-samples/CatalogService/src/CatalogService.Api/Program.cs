using CatalogService;
using CatalogService.Common;
using CatalogService.Persistence;
using JasperFx;
using JasperFx.CodeGeneration;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.FluentValidation;
using Wolverine.Postgresql;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiTelemetry();
builder.Host.UseApiLogging(builder.Configuration);

builder.Host.UseWolverine(opts =>
{
    opts.UseRuntimeCompilation();
    opts.ServiceLocationPolicy = JasperFx.CodeGeneration.Model.ServiceLocationPolicy.AlwaysAllowed;
    opts.PersistMessagesWithPostgresql(builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable. In Development, appsettings.Development.json has one."), "wolverine");
    opts.UseEntityFrameworkCoreTransactions();
    // The Migrations project creates Wolverine's tables; the Api never changes the schema.
    opts.AutoBuildMessageStorageOnStartup = AutoCreate.None;
    opts.UseFluentValidation(RegistrationBehavior.ExplicitRegistration);
});

// Compile Wolverine's handler code at startup outside Development too (Wolverine 7 otherwise
// expects pre-generated code there). To start faster in production, pre-generate it and use
// TypeLoadMode.Static instead: https://wolverinefx.net/guide/codegen.html
builder.Services.CritterStackDefaults(critter => critter.Production.GeneratedCodeMode = TypeLoadMode.Dynamic);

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
