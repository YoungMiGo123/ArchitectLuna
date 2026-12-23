using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.StartJob;

public sealed class StartJobValidator : AbstractValidator<StartJobCommand>
{
    public StartJobValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
