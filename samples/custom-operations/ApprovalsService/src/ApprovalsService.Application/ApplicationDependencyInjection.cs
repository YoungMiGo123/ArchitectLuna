using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ApprovalsService.Application;

/// <summary>
/// Registers everything the Application layer owns: the dispatcher's handler discovery and
/// the FluentValidation validators. This class is also the Application assembly's anchor
/// type for assembly scanning.
/// </summary>
public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped);
        services.AddValidatorsFromAssembly(typeof(ApplicationDependencyInjection).Assembly);
        return services;
    }
}
