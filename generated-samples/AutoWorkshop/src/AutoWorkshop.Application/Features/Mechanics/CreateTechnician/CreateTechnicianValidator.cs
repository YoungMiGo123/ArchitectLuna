using FluentValidation;

namespace AutoWorkshop.Application.Features.Mechanics.CreateTechnician;

public sealed class CreateTechnicianValidator : AbstractValidator<CreateTechnicianCommand>
{
    public CreateTechnicianValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.HourlyRateCents).GreaterThan(0);
    }
}
