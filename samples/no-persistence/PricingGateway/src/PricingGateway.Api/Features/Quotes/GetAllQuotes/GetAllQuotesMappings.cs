
using PricingGateway.Features.Quotes.GetAllQuotes.Contracts;


namespace PricingGateway.Features.Quotes.GetAllQuotes;

public static class GetAllQuotesMappings
{


    public static GetAllQuotesResponse ToResponse(this GetAllQuotesResult result) =>
        new(result.Id, result.ProductCode, result.Quantity, result.UnitPrice);

}
