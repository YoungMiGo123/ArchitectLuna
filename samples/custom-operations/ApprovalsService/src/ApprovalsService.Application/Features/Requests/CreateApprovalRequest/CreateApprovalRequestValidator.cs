using FluentValidation;

namespace ApprovalsService.Application.Features.Requests.CreateApprovalRequest;

public sealed class CreateApprovalRequestValidator : AbstractValidator<CreateApprovalRequestCommand>
{
    public CreateApprovalRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.RequestedBy).NotEmpty();
        RuleFor(x => x.AmountCents).GreaterThan(0);
        RuleFor(x => x.Status).NotEmpty();
    }
}
