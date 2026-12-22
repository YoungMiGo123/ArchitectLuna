
using PricingGateway.Features.Quotes.CreateQuote.Contracts;


namespace PricingGateway.Features.Quotes.CreateQuote;

public static class CreateQuoteMappings
{

    public static CreateQuoteCommand ToCommand(this CreateQuoteRequest request) =>
        new(request.ProductCode, request.Quantity, request.UnitPrice);



    public static CreateQuoteResponse ToResponse(this CreateQuoteResult result) =>
        new(result.Id);

}
