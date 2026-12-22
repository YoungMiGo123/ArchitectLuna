
using PricingGateway.Features.Quotes.GetQuoteById.Contracts;


namespace PricingGateway.Features.Quotes.GetQuoteById;

public static class GetQuoteByIdMappings
{


    public static GetQuoteByIdResponse ToResponse(this GetQuoteByIdResult result) =>
        new(result.Id, result.ProductCode, result.Quantity, result.UnitPrice);

}
