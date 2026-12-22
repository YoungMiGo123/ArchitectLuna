namespace ApprovalsService.Application.Features.Reports.GetApprovalStatistics.Contracts;

public sealed record GetApprovalStatisticsResponse(DateOnly From, DateOnly To);
