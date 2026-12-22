using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CatalogService.Persistence.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add`/`database update` can create a
/// CatalogServiceDbContext without the app's runtime DI container. The connection string comes from the
/// ConnectionStrings__Default environment variable (adding a migration doesn't need one), or --connection.
/// </summary>
public sealed class CatalogServiceDbContextFactory : IDesignTimeDbContextFactory<CatalogServiceDbContext>
{
    public CatalogServiceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CatalogServiceDbContext>();
        optionsBuilder.UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__Default"));
        return new CatalogServiceDbContext(optionsBuilder.Options, userContext: null!, clock: null!); // the tooling never saves entities
    }
}
