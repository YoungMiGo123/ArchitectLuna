using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.ListOpenTickets;
using SupportDesk.Features.Tickets.ListOpenTickets.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.ListOpenTickets;

public sealed class ListOpenTicketsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/tickets/list-open-tickets/{assignedAgentId}", async (Guid? assignedAgentId, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListOpenTicketsQuery(assignedAgentId), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<ListOpenTicketsResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
