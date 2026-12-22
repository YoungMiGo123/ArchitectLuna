
using PricingGateway.Features.Quotes.PriceProduct.Contracts;


namespace PricingGateway.Features.Quotes.PriceProduct;

public static class PriceProductMappings
{


    public static PriceProductResponse ToResponse(this PriceProductResult result) =>
        new(result.ProductCode, result.Quantity);

}
