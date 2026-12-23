using AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians;

public static class GetAllTechniciansMappings
{
    public static GetAllTechniciansResponse ToResponse(this GetAllTechniciansResult result) =>
        new(result.Id, result.FullName, result.HourlyRateCents);
}
