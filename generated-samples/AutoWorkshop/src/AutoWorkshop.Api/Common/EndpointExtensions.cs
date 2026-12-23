using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AutoWorkshop.Api.Common;

public static class EndpointExtensions
{
    /// <summary>
    /// Maps the health probes plus every generated endpoint — adding a feature
    /// never edits Program.cs.
    /// <list type="bullet">
    ///   <item><c>/health/live</c> (liveness): the process is up and not deadlocked. Never
    ///   checks dependencies — a database outage must not make the platform restart every instance.</item>
    ///   <item><c>/health/ready</c> (readiness): dependencies tagged "ready" (the database)
    ///   are reachable, so the instance may receive traffic.</item>
    ///   <item><c>/health/startup</c> (startup): the same checks as readiness; holds off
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

        foreach (var endpointType in typeof(EndpointExtensions).Assembly.GetTypes()
            .Where(t => typeof(IEndpointDefinition).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false }))
        {
            var endpoint = (IEndpointDefinition)Activator.CreateInstance(endpointType)!;
            endpoint.Map(app);
        }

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
