using EventsApi.Api.Common;
using EventsApi.Api.Responses;
using EventsApi.Api.Results;
using EventsApi.Application.Common.Results;
using EventsApi.Application.Features.Events.ListUpcomingEvents;
using EventsApi.Application.Features.Events.ListUpcomingEvents.Contracts;
using Mediator;


namespace EventsApi.Api.Features.Events.ListUpcomingEvents;

public sealed class ListUpcomingEventsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/events/list-upcoming-events", async ([AsParameters] ListUpcomingEventsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<ListUpcomingEventsResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
