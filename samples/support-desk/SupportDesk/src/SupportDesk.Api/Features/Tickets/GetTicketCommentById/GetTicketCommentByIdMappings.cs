
using SupportDesk.Features.Tickets.GetTicketCommentById.Contracts;


namespace SupportDesk.Features.Tickets.GetTicketCommentById;

public static class GetTicketCommentByIdMappings
{


    public static GetTicketCommentByIdResponse ToResponse(this GetTicketCommentByIdResult result) =>
        new(result.Id, result.TicketId, result.AuthorId, result.Body, result.IsInternal);

}
