using AutoWorkshop.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AutoWorkshop.Migrations;

/// <summary>
/// Creates the DbContext for this program and for `dotnet ef`, with the migrations in this project.
/// Adding a migration needs no database; `dotnet ef database update` reads ConnectionStrings__Default.
/// </summary>
public sealed class AutoWorkshopDbContextFactory : IDesignTimeDbContextFactory<AutoWorkshopDbContext>
{
    public AutoWorkshopDbContext CreateDbContext(string[] args) =>
        Create(Environment.GetEnvironmentVariable("ConnectionStrings__Default"));

    public static AutoWorkshopDbContext Create(string? connectionString)
    {
        var options = new DbContextOptionsBuilder<AutoWorkshopDbContext>()
            .UseNpgsql(connectionString, database => database
                .MigrationsAssembly(typeof(AutoWorkshopDbContextFactory).Assembly)
                .EnableRetryOnFailure())
            .Options;
        return new AutoWorkshopDbContext(options, userContext: null!, clock: null!); // migrations never save entities
    }
}
