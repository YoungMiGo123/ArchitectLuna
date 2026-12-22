using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.UpdateQuote;

public sealed class UpdateQuoteHandler : IRequestHandler<UpdateQuoteCommand, Result<UpdateQuoteResult>>
{

    public async ValueTask<Result<UpdateQuoteResult>> Handle(UpdateQuoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
