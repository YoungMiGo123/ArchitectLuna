using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.UpdateQuote;

public sealed record UpdateQuoteCommand(Guid Id, string ProductCode, int Quantity, decimal UnitPrice) : IRequest<Result<UpdateQuoteResult>>;
