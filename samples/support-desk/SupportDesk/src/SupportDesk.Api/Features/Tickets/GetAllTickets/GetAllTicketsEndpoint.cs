using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Tickets.GetAllTickets;
using SupportDesk.Features.Tickets.GetAllTickets.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Tickets.GetAllTickets;

public sealed class GetAllTicketsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/tickets", async ([AsParameters] GetAllTicketsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new SupportDesk.Responses.PagedResponse<GetAllTicketsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<SupportDesk.Responses.PagedResponse<GetAllTicketsResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
