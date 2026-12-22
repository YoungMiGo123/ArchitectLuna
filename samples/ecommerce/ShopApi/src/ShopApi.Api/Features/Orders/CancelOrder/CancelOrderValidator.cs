using FluentValidation;

namespace ShopApi.Features.Orders.CancelOrder;

public sealed class CancelOrderValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
