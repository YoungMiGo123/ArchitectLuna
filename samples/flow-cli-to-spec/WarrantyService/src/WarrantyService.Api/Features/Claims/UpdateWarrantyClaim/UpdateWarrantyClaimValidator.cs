using FluentValidation;

namespace WarrantyService.Features.Claims.UpdateWarrantyClaim;

public sealed class UpdateWarrantyClaimValidator : AbstractValidator<UpdateWarrantyClaimCommand>
{
    public UpdateWarrantyClaimValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ProductSerial).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CustomerEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.ReportedFault).NotEmpty();
    }
}
