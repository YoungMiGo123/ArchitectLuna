using Mediator;
using PricingGateway.Common.Results;

namespace PricingGateway.Features.Quotes.GetAllQuotes;

public sealed record GetAllQuotesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllQuotesResult>>>;
