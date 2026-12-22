using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.AssignTicket;
using SupportDesk.Features.Tickets.AssignTicket.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.AssignTicket;

public sealed class AssignTicketEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/tickets/{id}/assign-ticket", async (Guid id, AssignTicketRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<AssignTicketResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
