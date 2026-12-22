
using SupportDesk.Features.Tickets.GetTicketById.Contracts;


namespace SupportDesk.Features.Tickets.GetTicketById;

public static class GetTicketByIdMappings
{


    public static GetTicketByIdResponse ToResponse(this GetTicketByIdResult result) =>
        new(result.Id, result.Subject, result.RequesterEmail, result.Priority, result.Status, result.AssignedAgentId, result.OpenedAt);

}
