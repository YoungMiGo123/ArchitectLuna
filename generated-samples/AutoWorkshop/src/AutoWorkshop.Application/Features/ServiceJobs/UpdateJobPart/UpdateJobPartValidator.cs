using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart;

public sealed class UpdateJobPartValidator : AbstractValidator<UpdateJobPartCommand>
{
    public UpdateJobPartValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ServiceJobId).NotEmpty();
        RuleFor(x => x.PartId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
