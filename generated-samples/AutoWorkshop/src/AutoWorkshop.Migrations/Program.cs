using AutoWorkshop.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

// Brings the database up to date, then exits:
//   dotnet run --project src/AutoWorkshop.Migrations
// The Api never changes the schema. Run this before it: the AppHost and docker compose do so for you;
// in a pipeline, run it (or the image's "migrations" target) before the deploy.
// `architect-luna apply` adds a migration when an entity changes. After changing the mapping by hand:
//   dotnet ef migrations add <Name> --project src/AutoWorkshop.Migrations
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable.");

await using var dbContext = AutoWorkshopDbContextFactory.Create(connectionString);
if (!dbContext.Database.GetMigrations().Any() && dbContext.Model.GetEntityTypes().Any())
{
    throw new InvalidOperationException("There are entities but no migrations. Add the first one: dotnet ef migrations add Initial --project src/AutoWorkshop.Migrations");
}

await dbContext.Database.MigrateAsync();

Console.WriteLine("The database is up to date.");
