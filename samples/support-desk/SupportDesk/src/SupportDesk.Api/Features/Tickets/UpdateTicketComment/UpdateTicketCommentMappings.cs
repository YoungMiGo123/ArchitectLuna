
using SupportDesk.Features.Tickets.UpdateTicketComment.Contracts;


namespace SupportDesk.Features.Tickets.UpdateTicketComment;

public static class UpdateTicketCommentMappings
{

    public static UpdateTicketCommentCommand ToCommand(this UpdateTicketCommentRequest request, Guid id) =>
        new(id, request.TicketId, request.AuthorId, request.Body, request.IsInternal);



    public static UpdateTicketCommentResponse ToResponse(this UpdateTicketCommentResult result) =>
        new(result.Id);

}
