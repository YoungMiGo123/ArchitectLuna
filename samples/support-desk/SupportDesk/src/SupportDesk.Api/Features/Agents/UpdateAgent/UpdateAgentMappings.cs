
using SupportDesk.Features.Agents.UpdateAgent.Contracts;


namespace SupportDesk.Features.Agents.UpdateAgent;

public static class UpdateAgentMappings
{

    public static UpdateAgentCommand ToCommand(this UpdateAgentRequest request, Guid id) =>
        new(id, request.DisplayName, request.Email, request.IsOnline);



    public static UpdateAgentResponse ToResponse(this UpdateAgentResult result) =>
        new(result.Id);

}
