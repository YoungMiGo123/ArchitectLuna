using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CatalogService.Persistence.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add`/`database update` can create a
/// CatalogServiceDbContext without the app's runtime DI container. Uses the local development
/// connection string; pass --connection to target a different database.
/// </summary>
public sealed class CatalogServiceDbContextFactory : IDesignTimeDbContextFactory<CatalogServiceDbContext>
{
    public CatalogServiceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CatalogServiceDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=catalogservice;Username=postgres;Password=postgres");
        return new CatalogServiceDbContext(optionsBuilder.Options);
    }
}
