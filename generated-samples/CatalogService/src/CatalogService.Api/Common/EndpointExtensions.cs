using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CatalogService.Common;

public static class EndpointExtensions
{
    /// <summary>
    /// Maps the Kubernetes health probes plus every generated endpoint — adding a feature
    /// never edits Program.cs.
    /// <list type="bullet">
    ///   <item><c>/health/live</c> (livenessProbe): the process is up and not deadlocked. Never
    ///   checks dependencies — a database outage must not make Kubernetes restart every pod.</item>
    ///   <item><c>/health/ready</c> (readinessProbe): dependencies tagged "ready" (the database)
    ///   are reachable, so the pod may receive traffic.</item>
    ///   <item><c>/health/startup</c> (startupProbe): the same checks as readiness; holds off
    ///   liveness until the app has finished starting (e.g. schema initialisation).</item>
    ///   <item><c>/health</c>: alias of liveness (Docker HEALTHCHECK, older callers).</item>
    /// </list>
    /// Every probe answers 200/503 with a small JSON body listing each check.
    /// </summary>
    public static WebApplication MapApiEndpoints(this WebApplication app)
    {
        var live = new HealthCheckOptions { Predicate = check => check.Tags.Contains("live"), ResponseWriter = WriteHealthResponse };
        var ready = new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready"), ResponseWriter = WriteHealthResponse };
        app.MapHealthChecks("/health/live", live);
        app.MapHealthChecks("/health/ready", ready);
        app.MapHealthChecks("/health/startup", ready);
        app.MapHealthChecks("/health", live);

        app.MapControllers();

        return app;
    }

    private static Task WriteHealthResponse(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                durationMs = entry.Value.Duration.TotalMilliseconds,
            }),
        }));
    }
}
