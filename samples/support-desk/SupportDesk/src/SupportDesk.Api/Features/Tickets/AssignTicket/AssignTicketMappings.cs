
using SupportDesk.Features.Tickets.AssignTicket.Contracts;


namespace SupportDesk.Features.Tickets.AssignTicket;

public static class AssignTicketMappings
{

    public static AssignTicketCommand ToCommand(this AssignTicketRequest request, Guid id) =>
        new(id, request.AgentId);



    public static AssignTicketResponse ToResponse(this AssignTicketResult result) =>
        new(result.Id);

}
