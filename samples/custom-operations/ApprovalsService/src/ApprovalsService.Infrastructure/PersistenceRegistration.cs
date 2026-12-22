using ApprovalsService.Application.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ApprovalsService.Infrastructure;

/// <summary>
/// Registers the in-memory store (a process-lifetime singleton) — no external database, so
/// no schema initializer or DB health check is needed. Regenerated on every `generate`.
/// </summary>
public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<InMemoryStore>();
        services.AddSingleton<IInMemoryStore>(sp => sp.GetRequiredService<InMemoryStore>());
        return services;
    }
}
