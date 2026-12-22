
using SupportDesk.Features.Tickets.CreateTicket.Contracts;


namespace SupportDesk.Features.Tickets.CreateTicket;

public static class CreateTicketMappings
{

    public static CreateTicketCommand ToCommand(this CreateTicketRequest request) =>
        new(request.Subject, request.RequesterEmail, request.Priority, request.Status, request.AssignedAgentId, request.OpenedAt);



    public static CreateTicketResponse ToResponse(this CreateTicketResult result) =>
        new(result.Id);

}
