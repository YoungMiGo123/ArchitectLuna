using FluentValidation;

namespace PricingGateway.Features.Quotes.CreateQuote;

public sealed class CreateQuoteValidator : AbstractValidator<CreateQuoteCommand>
{
    public CreateQuoteValidator()
    {
        RuleFor(x => x.ProductCode).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0);
    }
}
