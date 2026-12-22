using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Reports.GetApprovalStatistics;

public sealed record GetApprovalStatisticsQuery(DateOnly From, DateOnly To) : IRequest<Result<GetApprovalStatisticsResult>>;
