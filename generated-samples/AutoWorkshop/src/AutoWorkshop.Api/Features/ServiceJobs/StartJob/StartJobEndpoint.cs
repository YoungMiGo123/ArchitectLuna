using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.StartJob;
using AutoWorkshop.Application.Features.ServiceJobs.StartJob.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.StartJob;

public sealed class StartJobEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/v1/service-jobs/{id}/start-job", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new StartJobCommand(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })
            .Produces<ApiResponse<StartJobResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
