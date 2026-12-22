using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Reports.GetApprovalStatistics;

public sealed class GetApprovalStatisticsHandler : IRequestHandler<GetApprovalStatisticsQuery, Result<GetApprovalStatisticsResult>>
{

    public async ValueTask<Result<GetApprovalStatisticsResult>> Handle(GetApprovalStatisticsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
