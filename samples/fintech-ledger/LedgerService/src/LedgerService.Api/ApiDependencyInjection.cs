using LedgerService.Api.Services;
using LedgerService.Application.Common.Abstractions;

namespace LedgerService.Api;

/// <summary>Registers the HTTP-facing services this Api project owns.</summary>
public static class ApiDependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddHealthChecks();
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, HttpUserContext>();
        return services;
    }
}
