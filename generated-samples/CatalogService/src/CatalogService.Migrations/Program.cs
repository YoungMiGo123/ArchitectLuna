using CatalogService.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

// Brings the database up to date, then exits:
//   dotnet run --project src/CatalogService.Migrations
// The Api never changes the schema. Run this before it: the AppHost and docker compose do so for you;
// in a pipeline, run it (or the image's "migrations" target) before the deploy.
// `architect-luna apply` adds a migration when an entity changes. After changing the mapping by hand:
//   dotnet ef migrations add <Name> --project src/CatalogService.Migrations
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable.");

await using var dbContext = CatalogServiceDbContextFactory.Create(connectionString);
if (!dbContext.Database.GetMigrations().Any() && dbContext.Model.GetEntityTypes().Any())
{
    throw new InvalidOperationException("There are entities but no migrations. Add the first one: dotnet ef migrations add Initial --project src/CatalogService.Migrations");
}

await dbContext.Database.MigrateAsync();

// Wolverine's message tables, in the "wolverine" schema.
builder.UseWolverine(options =>
{
    options.Discovery.DisableConventionalDiscovery();
    options.PersistMessagesWithPostgresql(connectionString, "wolverine");
});
using var host = builder.Build();
await host.Services.GetRequiredService<IMessageStore>().Admin.MigrateAsync();

Console.WriteLine("The database is up to date.");
