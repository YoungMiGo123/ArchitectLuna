using FluentValidation;

namespace AutoWorkshop.Application.Features.Mechanics.CreateMechanic;

public sealed class CreateMechanicValidator : AbstractValidator<CreateMechanicCommand>
{
    public CreateMechanicValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.HourlyRateCents).GreaterThan(0);
    }
}
