using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Parts.UpdatePart;
using AutoWorkshop.Application.Features.Parts.UpdatePart.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Parts.UpdatePart;

public sealed class UpdatePartEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/parts/{id}", async (Guid id, UpdatePartRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<UpdatePartResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Parts");
    }
}
