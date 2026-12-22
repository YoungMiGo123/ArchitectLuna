using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace ApprovalsService.Api.Common;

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

        foreach (var endpointType in typeof(EndpointExtensions).Assembly.GetTypes()
            .Where(t => typeof(IEndpointDefinition).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false }))
        {
            var endpoint = (IEndpointDefinition)Activator.CreateInstance(endpointType)!;
            endpoint.Map(app);
        }

        return app;
    }
}
