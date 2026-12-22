using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WarrantyService.Common.Abstractions;
using WarrantyService.Persistence.Services;

namespace WarrantyService.Persistence;

/// <summary>
/// Registers the technical implementations this solution's Infrastructure owns: the
/// date/time clock and — via the provider-generated <c>AddPersistence</c> extension (see
/// PersistenceRegistration.cs, regenerated on every `generate`) — the persistence provider,
/// its startup schema initialization, and its database health check.
/// </summary>
public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddPersistence(configuration);
        return services;
    }
}
