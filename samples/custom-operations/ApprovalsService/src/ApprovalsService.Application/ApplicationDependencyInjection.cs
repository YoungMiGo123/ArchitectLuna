using ApprovalsService.Application.Common.Behaviors;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace ApprovalsService.Application;

/// <summary>
/// Registers everything the Application layer owns: the dispatcher's handler discovery, its
/// validation pipeline and the FluentValidation validators. This class is also the Application assembly's anchor
/// type for assembly scanning.
/// </summary>
public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediator((MediatorOptions options) =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        services.AddValidatorsFromAssembly(typeof(ApplicationDependencyInjection).Assembly);
        return services;
    }
}
