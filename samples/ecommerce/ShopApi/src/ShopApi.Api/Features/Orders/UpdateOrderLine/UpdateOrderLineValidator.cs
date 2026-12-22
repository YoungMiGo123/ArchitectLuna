using FluentValidation;

namespace ShopApi.Features.Orders.UpdateOrderLine;

public sealed class UpdateOrderLineValidator : AbstractValidator<UpdateOrderLineCommand>
{
    public UpdateOrderLineValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
