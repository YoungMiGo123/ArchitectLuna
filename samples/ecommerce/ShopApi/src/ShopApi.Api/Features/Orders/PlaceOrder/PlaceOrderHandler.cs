using Mediator;

using ShopApi.Common.Results;


namespace ShopApi.Features.Orders.PlaceOrder;

public sealed class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Result<PlaceOrderResult>>
{

    public async ValueTask<Result<PlaceOrderResult>> Handle(PlaceOrderCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
