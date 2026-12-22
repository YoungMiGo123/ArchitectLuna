using FluentValidation;

namespace MembershipService.Features.Members.UpdateMember;

public sealed class UpdateMemberValidator : AbstractValidator<UpdateMemberCommand>
{
    public UpdateMemberValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty();
        RuleFor(x => x.ExternalId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Age).InclusiveBetween(18, 120);
        RuleFor(x => x.MonthlyFee).GreaterThanOrEqualTo(0).PrecisionScale(10, 2, false);
        RuleFor(x => x.LifetimeSpendCents).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MembershipNumber).NotEmpty().Matches("^MBR-[0-9]{6}$").WithMessage("Use the format MBR-123456.");
        RuleFor(x => x.CountryCode).NotEmpty().Length(2).Must(code => code == code.ToUpperInvariant());
        RuleFor(x => x.Bio).MaximumLength(500);
    }
}
