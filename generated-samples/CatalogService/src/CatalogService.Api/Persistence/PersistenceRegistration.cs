using Microsoft.EntityFrameworkCore;

namespace CatalogService.Persistence;

/// <summary>
/// Everything EF Core persistence registers: the DbContext factory (with connection resilience),
/// the Application-owned factory interface (Clean Architecture), a startup schema
/// initializer (only when database.applyMode is "on-startup"), and a database readiness
/// health check. Regenerated on every `generate`.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable (README.md shows how), or start the AppHost, which supplies it.");
        }

        services.AddDbContextFactory<CatalogServiceDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()), ServiceLifetime.Scoped);
        services.AddHostedService<DatabaseInitializer>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });
        return services;
    }
}
