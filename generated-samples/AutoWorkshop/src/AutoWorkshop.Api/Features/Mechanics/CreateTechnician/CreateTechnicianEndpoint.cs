using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Mechanics.CreateTechnician;
using AutoWorkshop.Application.Features.Mechanics.CreateTechnician.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Mechanics.CreateTechnician;

public sealed class CreateTechnicianEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/mechanics", async (CreateTechnicianRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/mechanics/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateTechnicianResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Mechanics");
    }
}
