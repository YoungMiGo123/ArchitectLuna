using AutoWorkshop.Application.Features.Mechanics.CreateTechnician.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.CreateTechnician;

public static class CreateTechnicianMappings
{
    public static CreateTechnicianCommand ToCommand(this CreateTechnicianRequest request) =>
        new(request.FullName, request.HourlyRateCents);

    public static CreateTechnicianResponse ToResponse(this CreateTechnicianResult result) =>
        new(result.Id);
}
