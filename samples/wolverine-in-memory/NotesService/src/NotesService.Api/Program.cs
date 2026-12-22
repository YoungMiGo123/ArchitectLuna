using JasperFx;
using JasperFx.CodeGeneration;
using NotesService.Api;
using NotesService.Api.Common;
using NotesService.Application;
using NotesService.Infrastructure;
using Wolverine;
using Wolverine.FluentValidation;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Host.UseApiLogging(builder.Configuration);

builder.Host.UseWolverine(opts =>
{
    opts.UseRuntimeCompilation();
    opts.ServiceLocationPolicy = JasperFx.CodeGeneration.Model.ServiceLocationPolicy.AlwaysAllowed;
    opts.Discovery.IncludeAssembly(typeof(ApplicationDependencyInjection).Assembly);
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
app.MapDefaultEndpoints();

app.Run();

// Exposed for WebApplicationFactory<Program> in the Api test project.
public partial class Program { }
