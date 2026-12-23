using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts;
using AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.GetAllJobParts;

public sealed class GetAllJobPartsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/service-jobs/job-parts", async ([AsParameters] GetAllJobPartsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new global::AutoWorkshop.Api.Responses.PagedResponse<GetAllJobPartsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })
            .Produces<ApiResponse<global::AutoWorkshop.Api.Responses.PagedResponse<GetAllJobPartsResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("JobParts");
    }
}
