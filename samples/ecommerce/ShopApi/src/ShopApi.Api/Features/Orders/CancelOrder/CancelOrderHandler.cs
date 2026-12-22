using Mediator;

using ShopApi.Common.Results;


namespace ShopApi.Features.Orders.CancelOrder;

public sealed class CancelOrderHandler : IRequestHandler<CancelOrderCommand, Result<CancelOrderResult>>
{

    public async ValueTask<Result<CancelOrderResult>> Handle(CancelOrderCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
