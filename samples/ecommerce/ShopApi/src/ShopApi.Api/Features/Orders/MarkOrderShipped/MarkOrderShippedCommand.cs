using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.MarkOrderShipped;

public sealed record MarkOrderShippedCommand(Guid Id, string TrackingNumber, string Carrier) : IRequest<Result<MarkOrderShippedResult>>;
