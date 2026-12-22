using InventoryService.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryService.Infrastructure;

/// <summary>
/// Everything EF Core persistence registers: the DbContext (with connection resilience),
/// the Application-owned DbContext interface mapping (Clean Architecture), a startup schema
/// initializer (only when database.applyMode is "on-startup"), and a database readiness
/// health check. Regenerated on every `generate`.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<InventoryServiceDbContext>(options => options.UseSqlServer(configuration.GetConnectionString("Default"), sql => sql.EnableRetryOnFailure()));
        services.AddScoped<IInventoryServiceDbContext>(sp => sp.GetRequiredService<InventoryServiceDbContext>());
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });
        return services;
    }
}
