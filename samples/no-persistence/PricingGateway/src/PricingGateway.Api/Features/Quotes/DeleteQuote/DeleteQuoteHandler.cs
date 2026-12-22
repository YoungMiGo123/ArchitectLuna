using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.DeleteQuote;

public sealed class DeleteQuoteHandler : IRequestHandler<DeleteQuoteCommand, Result<DeleteQuoteResult>>
{

    public async ValueTask<Result<DeleteQuoteResult>> Handle(DeleteQuoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
