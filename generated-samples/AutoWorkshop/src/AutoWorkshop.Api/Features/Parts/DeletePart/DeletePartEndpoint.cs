using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Parts.DeletePart;
using Mediator;

namespace AutoWorkshop.Api.Features.Parts.DeletePart;

public sealed class DeletePartEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/parts/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeletePartCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Parts");
    }
}
