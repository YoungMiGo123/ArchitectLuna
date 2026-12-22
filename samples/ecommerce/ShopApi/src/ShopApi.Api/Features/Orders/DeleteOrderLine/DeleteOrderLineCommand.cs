using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.DeleteOrderLine;

public sealed record DeleteOrderLineCommand(Guid Id) : IRequest<Result<DeleteOrderLineResult>>;
