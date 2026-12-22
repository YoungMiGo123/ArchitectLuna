using EventsApi.Api.Common;
using EventsApi.Api.Responses;
using EventsApi.Api.Results;
using EventsApi.Application.Common.Results;
using EventsApi.Application.Features.Events.DeleteEvent;
using FluentValidation;
using Mediator;


namespace EventsApi.Api.Features.Events.DeleteEvent;

public sealed class DeleteEventEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/events/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteEventCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
