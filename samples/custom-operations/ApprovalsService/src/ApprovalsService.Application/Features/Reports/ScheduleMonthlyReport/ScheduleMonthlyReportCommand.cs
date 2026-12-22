using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;

public sealed record ScheduleMonthlyReportCommand(int Month, int Year, string Recipients) : IRequest<Result<ScheduleMonthlyReportResult>>;
