using EventsApi.Api.Common;
using EventsApi.Api.Responses;
using EventsApi.Api.Results;
using EventsApi.Application.Common.Results;
using EventsApi.Application.Features.Events.GetSessionById;
using EventsApi.Application.Features.Events.GetSessionById.Contracts;
using Mediator;


namespace EventsApi.Api.Features.Events.GetSessionById;

public sealed class GetSessionByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/events/sessions/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetSessionByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetSessionByIdResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
