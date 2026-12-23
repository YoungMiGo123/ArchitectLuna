using AutoWorkshop.Application.Features.Mechanics.GetTechnicianById.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.GetTechnicianById;

public static class GetTechnicianByIdMappings
{
    public static GetTechnicianByIdResponse ToResponse(this GetTechnicianByIdResult result) =>
        new(result.Id, result.FullName, result.HourlyRateCents);
}
