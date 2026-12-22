using FluentValidation;

namespace LedgerService.Application.Features.Journal.ReverseEntry;

public sealed class ReverseEntryValidator : AbstractValidator<ReverseEntryCommand>
{
    public ReverseEntryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty();
    }
}
