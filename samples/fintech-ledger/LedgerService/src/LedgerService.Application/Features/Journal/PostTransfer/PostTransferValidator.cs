using FluentValidation;

namespace LedgerService.Application.Features.Journal.PostTransfer;

public sealed class PostTransferValidator : AbstractValidator<PostTransferCommand>
{
    public PostTransferValidator()
    {
        RuleFor(x => x.FromAccountId).NotEmpty();
        RuleFor(x => x.ToAccountId).NotEmpty();
        RuleFor(x => x.AmountCents).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.Reference).NotEmpty();
    }
}
