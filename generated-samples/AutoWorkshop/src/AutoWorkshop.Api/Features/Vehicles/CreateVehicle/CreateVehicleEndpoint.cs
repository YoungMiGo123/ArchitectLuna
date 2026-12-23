using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Vehicles.CreateVehicle;
using AutoWorkshop.Application.Features.Vehicles.CreateVehicle.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Vehicles.CreateVehicle;

public sealed class CreateVehicleEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/vehicles", async (CreateVehicleRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/vehicles/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateVehicleResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Vehicles");
    }
}
