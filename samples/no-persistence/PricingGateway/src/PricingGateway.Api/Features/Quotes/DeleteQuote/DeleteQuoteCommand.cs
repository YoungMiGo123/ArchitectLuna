using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.DeleteQuote;

public sealed record DeleteQuoteCommand(Guid Id) : IRequest<Result<DeleteQuoteResult>>;
