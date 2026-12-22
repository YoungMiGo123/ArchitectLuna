using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ShopApi.Persistence;

namespace ShopApi.Persistence.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add`/`database update` can create a
/// ShopApiDbContext without the app's runtime DI container. Uses the local development
/// connection string; pass --connection to target a different database.
/// </summary>
public sealed class ShopApiDbContextFactory : IDesignTimeDbContextFactory<ShopApiDbContext>
{
    public ShopApiDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ShopApiDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost,1433;Database=ShopApi;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True");
        return new ShopApiDbContext(optionsBuilder.Options);
    }
}
