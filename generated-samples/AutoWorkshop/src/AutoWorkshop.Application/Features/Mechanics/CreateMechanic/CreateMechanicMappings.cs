using AutoWorkshop.Application.Features.Mechanics.CreateMechanic.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.CreateMechanic;

public static class CreateMechanicMappings
{
    public static CreateMechanicCommand ToCommand(this CreateMechanicRequest request) =>
        new(request.FullName, request.HourlyRateCents);

    public static CreateMechanicResponse ToResponse(this CreateMechanicResult result) =>
        new(result.Id);
}
