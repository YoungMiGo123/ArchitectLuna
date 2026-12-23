using FluentValidation;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateTechnician;

public sealed class UpdateTechnicianValidator : AbstractValidator<UpdateTechnicianCommand>
{
    public UpdateTechnicianValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.HourlyRateCents).GreaterThan(0);
    }
}
