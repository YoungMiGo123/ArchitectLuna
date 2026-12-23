using AutoWorkshop.Application.Features.Mechanics.GetAllMechanics.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllMechanics;

public static class GetAllMechanicsMappings
{
    public static GetAllMechanicsResponse ToResponse(this GetAllMechanicsResult result) =>
        new(result.Id, result.FullName, result.HourlyRateCents);
}
