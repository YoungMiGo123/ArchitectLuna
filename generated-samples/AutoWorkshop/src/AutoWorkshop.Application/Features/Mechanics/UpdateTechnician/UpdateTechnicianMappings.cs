using AutoWorkshop.Application.Features.Mechanics.UpdateTechnician.Contracts;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateTechnician;

public static class UpdateTechnicianMappings
{
    public static UpdateTechnicianCommand ToCommand(this UpdateTechnicianRequest request, Guid id) =>
        new(id, request.FullName, request.HourlyRateCents);

    public static UpdateTechnicianResponse ToResponse(this UpdateTechnicianResult result) =>
        new(result.Id);
}
