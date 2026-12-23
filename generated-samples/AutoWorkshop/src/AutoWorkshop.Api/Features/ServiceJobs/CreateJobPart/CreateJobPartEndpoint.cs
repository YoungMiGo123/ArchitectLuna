using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart;
using AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.CreateJobPart;

public sealed class CreateJobPartEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/service-jobs/job-parts", async (CreateJobPartRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/service-jobs/job-parts/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateJobPartResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("JobParts");
    }
}
