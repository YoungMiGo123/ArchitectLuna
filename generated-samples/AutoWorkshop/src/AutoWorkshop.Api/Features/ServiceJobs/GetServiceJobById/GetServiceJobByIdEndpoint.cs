using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById;
using AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.GetServiceJobById;

public sealed class GetServiceJobByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/service-jobs/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetServiceJobByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<GetServiceJobByIdResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
