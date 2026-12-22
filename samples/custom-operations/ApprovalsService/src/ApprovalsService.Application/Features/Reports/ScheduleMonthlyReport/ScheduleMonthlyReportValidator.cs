using FluentValidation;

namespace ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;

public sealed class ScheduleMonthlyReportValidator : AbstractValidator<ScheduleMonthlyReportCommand>
{
    public ScheduleMonthlyReportValidator()
    {
        RuleFor(x => x.Recipients).NotEmpty();
    }
}
