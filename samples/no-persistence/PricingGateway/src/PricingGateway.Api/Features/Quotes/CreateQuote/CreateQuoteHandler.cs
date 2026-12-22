using Mediator;

using PricingGateway.Common.Results;


namespace PricingGateway.Features.Quotes.CreateQuote;

public sealed class CreateQuoteHandler : IRequestHandler<CreateQuoteCommand, Result<CreateQuoteResult>>
{

    public async ValueTask<Result<CreateQuoteResult>> Handle(CreateQuoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
