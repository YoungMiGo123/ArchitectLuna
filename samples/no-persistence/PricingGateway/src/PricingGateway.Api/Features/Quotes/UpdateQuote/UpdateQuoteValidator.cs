using FluentValidation;

namespace PricingGateway.Features.Quotes.UpdateQuote;

public sealed class UpdateQuoteValidator : AbstractValidator<UpdateQuoteCommand>
{
    public UpdateQuoteValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ProductCode).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0);
    }
}
