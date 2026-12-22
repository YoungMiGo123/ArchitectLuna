using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace CatalogService.Persistence;

/// <summary>
/// Ensures the database schema exists at startup. Applies EF Core migrations when the
/// project has any (the production path — add them with `dotnet ef migrations add`), and
/// otherwise creates the database and this context's tables so a freshly generated
/// solution runs against a real database immediately. (Not EnsureCreated: it skips a
/// database that already has any table, e.g. Wolverine's message tables.)
/// </summary>
public sealed class DatabaseInitializer : IHostedService
{
    private readonly IServiceProvider _services;

    public DatabaseInitializer(IServiceProvider services)
    {
        _services = services;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogServiceDbContext>>();
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        if (dbContext.Database.GetMigrations().Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            var creator = dbContext.GetService<IRelationalDatabaseCreator>();
            if (!await creator.ExistsAsync(cancellationToken))
            {
                await creator.CreateAsync(cancellationToken);
            }

            try
            {
                await creator.CreateTablesAsync(cancellationToken);
            }
            catch (DbException)
            {
                // The tables exist from an earlier start. To evolve the schema, add migrations.
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
