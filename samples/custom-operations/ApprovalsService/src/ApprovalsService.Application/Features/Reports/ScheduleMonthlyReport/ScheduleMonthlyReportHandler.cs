using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;

public sealed class ScheduleMonthlyReportHandler : IRequestHandler<ScheduleMonthlyReportCommand, Result<ScheduleMonthlyReportResult>>
{

    public async ValueTask<Result<ScheduleMonthlyReportResult>> Handle(ScheduleMonthlyReportCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
