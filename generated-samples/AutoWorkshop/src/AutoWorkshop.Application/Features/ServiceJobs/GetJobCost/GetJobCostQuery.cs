using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobCost;

public sealed record GetJobCostQuery(Guid Id) : IRequest<Result<GetJobCostResult>>;
