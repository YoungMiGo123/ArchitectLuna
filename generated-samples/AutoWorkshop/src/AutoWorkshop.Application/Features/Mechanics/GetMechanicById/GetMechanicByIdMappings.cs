using AutoWorkshop.Application.Features.Mechanics.GetMechanicById.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.GetMechanicById;

public static class GetMechanicByIdMappings
{
    public static GetMechanicByIdResponse ToResponse(this GetMechanicByIdResult result) =>
        new(result.Id, result.FullName, result.HourlyRateCents);
}
