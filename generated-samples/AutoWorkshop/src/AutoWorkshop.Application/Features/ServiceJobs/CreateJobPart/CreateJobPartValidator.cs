using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart;

public sealed class CreateJobPartValidator : AbstractValidator<CreateJobPartCommand>
{
    public CreateJobPartValidator()
    {
        RuleFor(x => x.ServiceJobId).NotEmpty();
        RuleFor(x => x.PartId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
