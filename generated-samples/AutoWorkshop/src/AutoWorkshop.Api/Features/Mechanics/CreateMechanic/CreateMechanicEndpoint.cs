using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Mechanics.CreateMechanic;
using AutoWorkshop.Application.Features.Mechanics.CreateMechanic.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Mechanics.CreateMechanic;

public sealed class CreateMechanicEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/mechanics", async (CreateMechanicRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/mechanics/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateMechanicResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Mechanics");
    }
}
