using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.PriceProduct;

public sealed class PriceProductHandler : IRequestHandler<PriceProductQuery, Result<PriceProductResult>>
{

    public async ValueTask<Result<PriceProductResult>> Handle(PriceProductQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
