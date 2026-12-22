using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CatalogService.Persistence;

/// <summary>Readiness check: reports Unhealthy until the database is reachable.</summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly CatalogServiceDbContext _dbContext;

    public DatabaseHealthCheck(CatalogServiceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database is not reachable.");
    }
}
