
using SupportDesk.Features.Tickets.ListOpenTickets.Contracts;


namespace SupportDesk.Features.Tickets.ListOpenTickets;

public static class ListOpenTicketsMappings
{


    public static ListOpenTicketsResponse ToResponse(this ListOpenTicketsResult result) =>
        new(result.AssignedAgentId);

}
