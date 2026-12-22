using EventsApi.Api.Services;
using EventsApi.Application.Common.Abstractions;

namespace EventsApi.Api;

/// <summary>Registers the HTTP-facing services this Api project owns.</summary>
public static class ApiDependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddHealthChecks();
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, HttpUserContext>();
        return services;
    }
}
