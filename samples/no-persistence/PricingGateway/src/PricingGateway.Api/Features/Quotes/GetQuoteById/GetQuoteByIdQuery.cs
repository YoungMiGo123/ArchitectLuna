using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.GetQuoteById;

public sealed record GetQuoteByIdQuery(Guid Id) : IRequest<Result<GetQuoteByIdResult>>;
