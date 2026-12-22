using FluentValidation;

namespace ShopApi.Features.Orders.MarkOrderShipped;

public sealed class MarkOrderShippedValidator : AbstractValidator<MarkOrderShippedCommand>
{
    public MarkOrderShippedValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TrackingNumber).NotEmpty();
        RuleFor(x => x.Carrier).NotEmpty();
    }
}
