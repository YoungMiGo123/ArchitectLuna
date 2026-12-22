
using SupportDesk.Features.Tickets.GetAllTicketComments.Contracts;


namespace SupportDesk.Features.Tickets.GetAllTicketComments;

public static class GetAllTicketCommentsMappings
{


    public static GetAllTicketCommentsResponse ToResponse(this GetAllTicketCommentsResult result) =>
        new(result.Id, result.TicketId, result.AuthorId, result.Body, result.IsInternal);

}
