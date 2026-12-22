using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PricingGateway.Persistence;

/// <summary>
/// No persistence configured (--persistence none): handlers hold protected placeholders,
/// so there is nothing to register. Present (as a no-op) so AddInfrastructure can call
/// AddPersistence unconditionally regardless of the chosen provider.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration) => services;
}
