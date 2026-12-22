
using CatalogService.Features.Products.FindBySku.Contracts;


namespace CatalogService.Features.Products.FindBySku;

public static class FindBySkuMappings
{


    public static FindBySkuResponse ToResponse(this FindBySkuResult result) =>
        new(result.Sku);

}
