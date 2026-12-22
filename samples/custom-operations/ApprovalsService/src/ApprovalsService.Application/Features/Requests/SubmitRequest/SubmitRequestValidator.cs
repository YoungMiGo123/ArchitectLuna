using FluentValidation;

namespace ApprovalsService.Application.Features.Requests.SubmitRequest;

public sealed class SubmitRequestValidator : AbstractValidator<SubmitRequestCommand>
{
    public SubmitRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.RequestedBy).NotEmpty();
    }
}
