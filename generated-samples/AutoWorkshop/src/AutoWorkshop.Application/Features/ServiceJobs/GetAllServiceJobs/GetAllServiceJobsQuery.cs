using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs;

public sealed record GetAllServiceJobsQuery(int Page = 1, int PageSize = 20, Guid? VehicleId = null, Guid? MechanicId = null) : IRequest<Result<PagedResult<GetAllServiceJobsResult>>>;
