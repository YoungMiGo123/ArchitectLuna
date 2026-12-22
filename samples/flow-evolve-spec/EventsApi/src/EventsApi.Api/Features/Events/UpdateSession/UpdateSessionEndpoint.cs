using EventsApi.Api.Common;
using EventsApi.Api.Responses;
using EventsApi.Api.Results;
using EventsApi.Application.Common.Results;
using EventsApi.Application.Features.Events.UpdateSession;
using EventsApi.Application.Features.Events.UpdateSession.Contracts;
using Mediator;


namespace EventsApi.Api.Features.Events.UpdateSession;

public sealed class UpdateSessionEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/events/sessions/{id}", async (Guid id, UpdateSessionRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateSessionResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
