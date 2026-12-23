using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Vehicles.DeleteVehicle;
using Mediator;

namespace AutoWorkshop.Api.Features.Vehicles.DeleteVehicle;

public sealed class DeleteVehicleEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/vehicles/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteVehicleCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Vehicles");
    }
}
