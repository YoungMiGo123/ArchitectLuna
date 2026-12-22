
using SupportDesk.Features.Tickets.CreateTicketComment.Contracts;


namespace SupportDesk.Features.Tickets.CreateTicketComment;

public static class CreateTicketCommentMappings
{

    public static CreateTicketCommentCommand ToCommand(this CreateTicketCommentRequest request) =>
        new(request.TicketId, request.AuthorId, request.Body, request.IsInternal);



    public static CreateTicketCommentResponse ToResponse(this CreateTicketCommentResult result) =>
        new(result.Id);

}
