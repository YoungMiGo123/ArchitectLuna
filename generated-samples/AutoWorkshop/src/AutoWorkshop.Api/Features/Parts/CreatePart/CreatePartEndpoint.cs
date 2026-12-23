using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Parts.CreatePart;
using AutoWorkshop.Application.Features.Parts.CreatePart.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Parts.CreatePart;

public sealed class CreatePartEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/parts", async (CreatePartRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/parts/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreatePartResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Parts");
    }
}
