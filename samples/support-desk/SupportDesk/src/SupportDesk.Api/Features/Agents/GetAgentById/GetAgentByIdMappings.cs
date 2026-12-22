
using SupportDesk.Features.Agents.GetAgentById.Contracts;


namespace SupportDesk.Features.Agents.GetAgentById;

public static class GetAgentByIdMappings
{


    public static GetAgentByIdResponse ToResponse(this GetAgentByIdResult result) =>
        new(result.Id, result.DisplayName, result.Email, result.IsOnline);

}
