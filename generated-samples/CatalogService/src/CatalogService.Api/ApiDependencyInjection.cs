using System.Diagnostics;
using CatalogService.Common;
using CatalogService.Common.Abstractions;
using CatalogService.Services;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CatalogService;

/// <summary>Registers the HTTP-facing services this Api project owns.</summary>
public static class ApiDependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers(options =>
            options.Conventions.Add(new RouteTokenTransformerConvention(new KebabCaseRouteTransformer())));

        // RFC 7807 Problem Details for every error response, each carrying the request's
        // trace and correlation IDs.
        services.AddProblemDetails(options => options.CustomizeProblemDetails = problem =>
        {
            problem.ProblemDetails.Instance ??= $"{problem.HttpContext.Request.Method} {problem.HttpContext.Request.Path}";
            problem.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? problem.HttpContext.TraceIdentifier);
            if (problem.HttpContext.Items[CorrelationIdMiddleware.HeaderName] is string correlationId)
            {
                problem.ProblemDetails.Extensions.TryAdd("correlationId", correlationId);
            }
        });
        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        // The liveness probe's only check: the process answers. Dependencies are "ready" checks.
        services.AddHealthChecks().AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" });

        // Retries, timeouts and a circuit breaker on every HttpClient made by IHttpClientFactory.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, HttpUserContext>();
        return services;
    }
}
