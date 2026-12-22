using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.ListCustomerOrders;

public sealed record ListCustomerOrdersQuery(Guid CustomerId) : IRequest<Result<ListCustomerOrdersResult>>;
