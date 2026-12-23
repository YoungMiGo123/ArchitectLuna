using FluentValidation;

namespace AutoWorkshop.Application.Features.Parts.UpdatePart;

public sealed class UpdatePartValidator : AbstractValidator<UpdatePartCommand>
{
    public UpdatePartValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.PriceCents).GreaterThan(0);
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
    }
}
