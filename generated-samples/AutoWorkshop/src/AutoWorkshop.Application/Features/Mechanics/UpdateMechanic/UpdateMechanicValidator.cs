using FluentValidation;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateMechanic;

public sealed class UpdateMechanicValidator : AbstractValidator<UpdateMechanicCommand>
{
    public UpdateMechanicValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.HourlyRateCents).GreaterThan(0);
    }
}
