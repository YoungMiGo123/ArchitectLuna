
using SupportDesk.Features.Agents.GetAllAgents.Contracts;


namespace SupportDesk.Features.Agents.GetAllAgents;

public static class GetAllAgentsMappings
{


    public static GetAllAgentsResponse ToResponse(this GetAllAgentsResult result) =>
        new(result.Id, result.DisplayName, result.Email, result.IsOnline);

}
