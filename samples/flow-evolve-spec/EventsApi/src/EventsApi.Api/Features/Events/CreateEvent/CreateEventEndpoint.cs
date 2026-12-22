using EventsApi.Api.Common;
using EventsApi.Api.Responses;
using EventsApi.Api.Results;
using EventsApi.Application.Common.Results;
using EventsApi.Application.Features.Events.CreateEvent;
using EventsApi.Application.Features.Events.CreateEvent.Contracts;
using FluentValidation;
using Mediator;


namespace EventsApi.Api.Features.Events.CreateEvent;

public sealed class CreateEventEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/events", async (CreateEventRequest request, IValidator<CreateEventCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/events/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateEventResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
