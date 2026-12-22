using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace InventoryService.Api.Common;

public static class EndpointExtensions
{
    /// <summary>
    /// Maps the health probes plus every generated endpoint — adding a feature never edits
    /// Program.cs. Liveness (<c>/health</c>) reports the process is up; readiness
    /// (<c>/health/ready</c>) runs the DB-tagged checks so an orchestrator can tell "started"
    /// from "can actually serve traffic".
    /// </summary>
    public static WebApplication MapApiEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

        app.MapControllers();

        return app;
    }
}
