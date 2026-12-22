using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.CancelOrder;

public sealed record CancelOrderCommand(Guid Id, string? Reason) : IRequest<Result<CancelOrderResult>>;
