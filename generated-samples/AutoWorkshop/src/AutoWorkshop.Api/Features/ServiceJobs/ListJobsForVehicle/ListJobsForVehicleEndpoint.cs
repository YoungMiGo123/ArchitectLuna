using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle;
using AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.ServiceJobs.ListJobsForVehicle;

public sealed class ListJobsForVehicleEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/service-jobs/list-jobs-for-vehicle/{vehicleId}", async (Guid vehicleId, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListJobsForVehicleQuery(vehicleId), cancellationToken);
            return result.ToOkResponse(value => value.Select(item => item.ToResponse()).ToList());
        })
            .Produces<ApiResponse<IReadOnlyList<ListJobsForVehicleResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("ServiceJobs");
    }
}
