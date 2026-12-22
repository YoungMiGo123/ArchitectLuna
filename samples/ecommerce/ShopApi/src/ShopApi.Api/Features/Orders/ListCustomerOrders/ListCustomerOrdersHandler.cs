using Mediator;

using ShopApi.Common.Results;


namespace ShopApi.Features.Orders.ListCustomerOrders;

public sealed class ListCustomerOrdersHandler : IRequestHandler<ListCustomerOrdersQuery, Result<ListCustomerOrdersResult>>
{

    public async ValueTask<Result<ListCustomerOrdersResult>> Handle(ListCustomerOrdersQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
