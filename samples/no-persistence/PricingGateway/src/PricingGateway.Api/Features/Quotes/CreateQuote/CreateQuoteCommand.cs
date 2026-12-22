using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.CreateQuote;

public sealed record CreateQuoteCommand(string ProductCode, int Quantity, decimal UnitPrice) : IRequest<Result<CreateQuoteResult>>;
