
using ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport.Contracts;


namespace ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;

public static class ScheduleMonthlyReportMappings
{

    public static ScheduleMonthlyReportCommand ToCommand(this ScheduleMonthlyReportRequest request) =>
        new(request.Month, request.Year, request.Recipients);



    public static ScheduleMonthlyReportResponse ToResponse(this ScheduleMonthlyReportResult result) =>
        new(result.Id);

}
