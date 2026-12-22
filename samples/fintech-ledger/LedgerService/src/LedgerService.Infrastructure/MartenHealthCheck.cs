using Marten;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LedgerService.Infrastructure;

/// <summary>Readiness check: reports Unhealthy until the Marten/Postgres store is reachable.</summary>
public sealed class MartenHealthCheck : IHealthCheck
{
    private readonly IDocumentStore _store;

    public MartenHealthCheck(IDocumentStore store)
    {
        _store = store;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var session = _store.QuerySession();
            await session.QueryAsync<int>("select 1", cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("The Marten store is not reachable.", ex);
        }
    }
}
