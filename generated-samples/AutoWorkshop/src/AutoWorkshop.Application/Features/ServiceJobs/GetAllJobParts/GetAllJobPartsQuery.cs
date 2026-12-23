using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts;

public sealed record GetAllJobPartsQuery(int Page = 1, int PageSize = 20, Guid? ServiceJobId = null, Guid? PartId = null) : IRequest<Result<PagedResult<GetAllJobPartsResult>>>;
