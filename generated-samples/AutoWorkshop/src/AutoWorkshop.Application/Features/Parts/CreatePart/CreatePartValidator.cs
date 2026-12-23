using FluentValidation;

namespace AutoWorkshop.Application.Features.Parts.CreatePart;

public sealed class CreatePartValidator : AbstractValidator<CreatePartCommand>
{
    public CreatePartValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.PriceCents).GreaterThan(0);
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
    }
}
