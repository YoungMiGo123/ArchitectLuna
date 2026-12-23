using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs;
using AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.GetAllServiceJobs;

public sealed class GetAllServiceJobsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/service-jobs", async ([AsParameters] GetAllServiceJobsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new global::AutoWorkshop.Api.Responses.PagedResponse<GetAllServiceJobsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })
            .Produces<ApiResponse<global::AutoWorkshop.Api.Responses.PagedResponse<GetAllServiceJobsResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
