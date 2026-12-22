using InventoryService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InventoryService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add`/`database update` can create a
/// InventoryServiceDbContext without the app's runtime DI container. Uses the local development
/// connection string; pass --connection to target a different database.
/// </summary>
public sealed class InventoryServiceDbContextFactory : IDesignTimeDbContextFactory<InventoryServiceDbContext>
{
    public InventoryServiceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InventoryServiceDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost,1433;Database=InventoryService;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True");
        return new InventoryServiceDbContext(optionsBuilder.Options);
    }
}
