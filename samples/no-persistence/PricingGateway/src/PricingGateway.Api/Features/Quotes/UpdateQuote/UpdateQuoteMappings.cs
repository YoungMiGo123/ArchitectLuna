
using PricingGateway.Features.Quotes.UpdateQuote.Contracts;


namespace PricingGateway.Features.Quotes.UpdateQuote;

public static class UpdateQuoteMappings
{

    public static UpdateQuoteCommand ToCommand(this UpdateQuoteRequest request, Guid id) =>
        new(id, request.ProductCode, request.Quantity, request.UnitPrice);



    public static UpdateQuoteResponse ToResponse(this UpdateQuoteResult result) =>
        new(result.Id);

}
