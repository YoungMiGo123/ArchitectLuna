using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CatalogService.Migrations;

/// <summary>
/// Creates the DbContext for this program and for `dotnet ef`, with the migrations in this project.
/// Adding a migration needs no database; `dotnet ef database update` reads ConnectionStrings__Default.
/// </summary>
public sealed class CatalogServiceDbContextFactory : IDesignTimeDbContextFactory<CatalogServiceDbContext>
{
    public CatalogServiceDbContext CreateDbContext(string[] args) =>
        Create(Environment.GetEnvironmentVariable("ConnectionStrings__Default"));

    public static CatalogServiceDbContext Create(string? connectionString)
    {
        var options = new DbContextOptionsBuilder<CatalogServiceDbContext>()
            .UseNpgsql(connectionString, database => database
                .MigrationsAssembly(typeof(CatalogServiceDbContextFactory).Assembly)
                .EnableRetryOnFailure())
            .Options;
        return new CatalogServiceDbContext(options, userContext: null!, clock: null!); // migrations never save entities
    }
}
