using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle;

public sealed record ListJobsForVehicleQuery(Guid VehicleId) : IRequest<Result<IReadOnlyList<ListJobsForVehicleResult>>>;
