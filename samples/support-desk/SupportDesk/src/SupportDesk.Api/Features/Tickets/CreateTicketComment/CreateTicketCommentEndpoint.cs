using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.CreateTicketComment;
using SupportDesk.Features.Tickets.CreateTicketComment.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.CreateTicketComment;

public sealed class CreateTicketCommentEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/tickets/ticket-comments", async (CreateTicketCommentRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/tickets/ticket-comments/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateTicketCommentResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
