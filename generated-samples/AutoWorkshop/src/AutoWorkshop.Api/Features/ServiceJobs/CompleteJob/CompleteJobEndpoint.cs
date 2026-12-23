using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.CompleteJob;
using AutoWorkshop.Application.Features.ServiceJobs.CompleteJob.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.CompleteJob;

public sealed class CompleteJobEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/service-jobs/{id}/complete-job", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new CompleteJobCommand(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<CompleteJobResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
