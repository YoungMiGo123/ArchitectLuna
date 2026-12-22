using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.GetAllQuotes;

public sealed class GetAllQuotesHandler : IRequestHandler<GetAllQuotesQuery, Result<PagedResult<GetAllQuotesResult>>>
{

    public async ValueTask<Result<PagedResult<GetAllQuotesResult>>> Handle(GetAllQuotesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
