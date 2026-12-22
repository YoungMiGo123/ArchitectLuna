using FluentValidation;

namespace WarrantyService.Features.Claims.ApproveClaim;

public sealed class ApproveClaimValidator : AbstractValidator<ApproveClaimCommand>
{
    public ApproveClaimValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ApprovedBy).NotEmpty();
    }
}
