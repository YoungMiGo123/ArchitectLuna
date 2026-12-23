using FluentValidation;

namespace AutoWorkshop.Application.Features.Vehicles.UpdateVehicle;

public sealed class UpdateVehicleValidator : AbstractValidator<UpdateVehicleCommand>
{
    public UpdateVehicleValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Registration).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Make).NotEmpty();
        RuleFor(x => x.Year).InclusiveBetween((short)1950, (short)2100);
        RuleFor(x => x.Vin).NotEmpty();
    }
}
