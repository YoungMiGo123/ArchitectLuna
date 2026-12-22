using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.PriceProduct;

public sealed record PriceProductQuery(string ProductCode, int Quantity) : IRequest<Result<PriceProductResult>>;
