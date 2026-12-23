using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob;

public sealed class CreateServiceJobValidator : AbstractValidator<CreateServiceJobCommand>
{
    public CreateServiceJobValidator()
    {
        RuleFor(x => x.VehicleId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.BookedFor).NotEmpty();
        RuleFor(x => x.LabourCents).GreaterThanOrEqualTo(0);
    }
}
