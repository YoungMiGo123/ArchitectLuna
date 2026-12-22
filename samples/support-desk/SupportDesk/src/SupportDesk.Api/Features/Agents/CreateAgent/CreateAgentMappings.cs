
using SupportDesk.Features.Agents.CreateAgent.Contracts;


namespace SupportDesk.Features.Agents.CreateAgent;

public static class CreateAgentMappings
{

    public static CreateAgentCommand ToCommand(this CreateAgentRequest request) =>
        new(request.DisplayName, request.Email, request.IsOnline);



    public static CreateAgentResponse ToResponse(this CreateAgentResult result) =>
        new(result.Id);

}
