using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians;
using AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Mechanics.GetAllTechnicians;

public sealed class GetAllTechniciansEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/mechanics", async ([AsParameters] GetAllTechniciansQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new global::AutoWorkshop.Api.Responses.PagedResponse<GetAllTechniciansResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })
            .Produces<ApiResponse<global::AutoWorkshop.Api.Responses.PagedResponse<GetAllTechniciansResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Mechanics");
    }
}
