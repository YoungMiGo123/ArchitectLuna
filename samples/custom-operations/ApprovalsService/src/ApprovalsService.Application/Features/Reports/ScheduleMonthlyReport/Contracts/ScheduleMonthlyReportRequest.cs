namespace ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport.Contracts;

public sealed record ScheduleMonthlyReportRequest(int Month, int Year, string Recipients);
