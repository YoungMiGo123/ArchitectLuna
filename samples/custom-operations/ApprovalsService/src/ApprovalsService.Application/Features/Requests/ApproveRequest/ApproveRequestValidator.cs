using FluentValidation;

namespace ApprovalsService.Application.Features.Requests.ApproveRequest;

public sealed class ApproveRequestValidator : AbstractValidator<ApproveRequestCommand>
{
    public ApproveRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ApprovedBy).NotEmpty();
    }
}
