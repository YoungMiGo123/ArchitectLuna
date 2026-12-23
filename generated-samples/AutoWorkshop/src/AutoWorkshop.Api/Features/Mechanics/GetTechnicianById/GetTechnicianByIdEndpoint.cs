using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Mechanics.GetTechnicianById;
using AutoWorkshop.Application.Features.Mechanics.GetTechnicianById.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Mechanics.GetTechnicianById;

public sealed class GetTechnicianByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/mechanics/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetTechnicianByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<GetTechnicianByIdResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Mechanics");
    }
}
