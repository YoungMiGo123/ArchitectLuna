using FluentValidation;

namespace ApprovalsService.Application.Features.Requests.UpdateApprovalRequest;

public sealed class UpdateApprovalRequestValidator : AbstractValidator<UpdateApprovalRequestCommand>
{
    public UpdateApprovalRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.RequestedBy).NotEmpty();
        RuleFor(x => x.AmountCents).GreaterThan(0);
        RuleFor(x => x.Status).NotEmpty();
    }
}
