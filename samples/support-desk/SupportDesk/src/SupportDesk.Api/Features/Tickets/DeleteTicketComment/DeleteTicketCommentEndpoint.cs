using FluentValidation;
using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.DeleteTicketComment;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.DeleteTicketComment;

public sealed class DeleteTicketCommentEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/tickets/ticket-comments/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteTicketCommentCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
