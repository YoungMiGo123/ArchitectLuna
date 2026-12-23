using FluentValidation;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob;

public sealed class UpdateServiceJobValidator : AbstractValidator<UpdateServiceJobCommand>
{
    public UpdateServiceJobValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.VehicleId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.BookedFor).NotEmpty();
        RuleFor(x => x.LabourCents).GreaterThanOrEqualTo(0);
    }
}
