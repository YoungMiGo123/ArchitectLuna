using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.CreateTicket;
using SupportDesk.Features.Tickets.CreateTicket.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.CreateTicket;

public sealed class CreateTicketEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/tickets", async (CreateTicketRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/tickets/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateTicketResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
