using AutoWorkshop.Application.Features.Mechanics.UpdateMechanic.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateMechanic;

public static class UpdateMechanicMappings
{
    public static UpdateMechanicCommand ToCommand(this UpdateMechanicRequest request, Guid id) =>
        new(id, request.FullName, request.HourlyRateCents);

    public static UpdateMechanicResponse ToResponse(this UpdateMechanicResult result) =>
        new(result.Id);
}
