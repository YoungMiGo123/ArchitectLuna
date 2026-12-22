using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.GetQuoteById;

public sealed class GetQuoteByIdHandler : IRequestHandler<GetQuoteByIdQuery, Result<GetQuoteByIdResult>>
{

    public async ValueTask<Result<GetQuoteByIdResult>> Handle(GetQuoteByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
