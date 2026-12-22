using System.Diagnostics;
using InventoryService.Api.Common;
using InventoryService.Api.Services;
using InventoryService.Application.Common.Abstractions;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace InventoryService.Api;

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
        services.AddHealthChecks();
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, HttpUserContext>();
        return services;
    }
}
