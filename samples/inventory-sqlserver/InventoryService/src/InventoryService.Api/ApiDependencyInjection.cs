using InventoryService.Api.Services;
using InventoryService.Application.Common.Abstractions;

namespace InventoryService.Api;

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
