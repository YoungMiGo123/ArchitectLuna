
using SupportDesk.Features.Tickets.UpdateTicket.Contracts;


namespace SupportDesk.Features.Tickets.UpdateTicket;

public static class UpdateTicketMappings
{

    public static UpdateTicketCommand ToCommand(this UpdateTicketRequest request, Guid id) =>
        new(id, request.Subject, request.RequesterEmail, request.Priority, request.Status, request.AssignedAgentId, request.OpenedAt);



    public static UpdateTicketResponse ToResponse(this UpdateTicketResult result) =>
        new(result.Id);

}
