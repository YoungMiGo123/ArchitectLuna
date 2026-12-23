using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AutoWorkshop.Infrastructure;

/// <summary>
/// Everything EF Core persistence registers: the DbContext factory (with connection resilience),
/// the Application-owned factory interface (Clean Architecture), a check at startup that the
/// Migrations project has run, and a database readiness
/// health check. Regenerated on every `generate`.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable. In Development, appsettings.Development.json has one.");
        }

        services.AddDbContextFactory<AutoWorkshopDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()), ServiceLifetime.Scoped);
        services.AddScoped<IAutoWorkshopDbContextFactory, RequestDbContextFactory>();
        services.AddHostedService<DatabaseSchemaCheck>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });
        return services;
    }
}
