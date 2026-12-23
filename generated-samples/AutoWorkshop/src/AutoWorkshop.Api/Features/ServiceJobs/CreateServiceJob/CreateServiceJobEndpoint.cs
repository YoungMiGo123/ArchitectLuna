using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob;
using AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.CreateServiceJob;

public sealed class CreateServiceJobEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/service-jobs", async (CreateServiceJobRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/v1/service-jobs/{value.Id}", value => value.ToResponse());
        })
            .Produces<ApiResponse<CreateServiceJobResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
