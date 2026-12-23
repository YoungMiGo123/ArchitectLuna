using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.CompleteJob;

public sealed class CompleteJobValidator : AbstractValidator<CompleteJobCommand>
{
    public CompleteJobValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
