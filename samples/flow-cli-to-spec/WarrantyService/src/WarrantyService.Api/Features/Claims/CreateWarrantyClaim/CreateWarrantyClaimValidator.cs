using FluentValidation;

namespace WarrantyService.Features.Claims.CreateWarrantyClaim;

public sealed class CreateWarrantyClaimValidator : AbstractValidator<CreateWarrantyClaimCommand>
{
    public CreateWarrantyClaimValidator()
    {
        RuleFor(x => x.ProductSerial).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CustomerEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.ReportedFault).NotEmpty();
    }
}
