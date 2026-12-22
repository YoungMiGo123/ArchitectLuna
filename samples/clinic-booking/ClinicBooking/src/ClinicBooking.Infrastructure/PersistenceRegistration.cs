using ClinicBooking.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicBooking.Infrastructure;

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
        services.AddDbContext<ClinicBookingDbContext>(options => options.UseNpgsql(configuration.GetConnectionString("Default"), npgsql => npgsql.EnableRetryOnFailure()));
        services.AddScoped<IClinicBookingDbContext>(sp => sp.GetRequiredService<ClinicBookingDbContext>());
        services.AddHostedService<DatabaseInitializer>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });
        return services;
    }
}
