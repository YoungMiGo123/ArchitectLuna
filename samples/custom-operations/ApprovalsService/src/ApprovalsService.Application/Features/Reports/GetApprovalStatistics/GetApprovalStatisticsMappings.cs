
using ApprovalsService.Application.Features.Reports.GetApprovalStatistics.Contracts;


namespace ApprovalsService.Application.Features.Reports.GetApprovalStatistics;

public static class GetApprovalStatisticsMappings
{


    public static GetApprovalStatisticsResponse ToResponse(this GetApprovalStatisticsResult result) =>
        new(result.From, result.To);

}
