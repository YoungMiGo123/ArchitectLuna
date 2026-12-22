
using SupportDesk.Features.Tickets.GetAllTickets.Contracts;


namespace SupportDesk.Features.Tickets.GetAllTickets;

public static class GetAllTicketsMappings
{


    public static GetAllTicketsResponse ToResponse(this GetAllTicketsResult result) =>
        new(result.Id, result.Subject, result.RequesterEmail, result.Priority, result.Status, result.AssignedAgentId, result.OpenedAt);

}
