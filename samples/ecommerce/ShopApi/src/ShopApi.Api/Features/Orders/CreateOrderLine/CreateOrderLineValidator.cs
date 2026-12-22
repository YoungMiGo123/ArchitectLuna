using FluentValidation;

namespace ShopApi.Features.Orders.CreateOrderLine;

public sealed class CreateOrderLineValidator : AbstractValidator<CreateOrderLineCommand>
{
    public CreateOrderLineValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
