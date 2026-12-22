
using CatalogService.Modules.Catalog.Features.Products.FindBySku.Contracts;


namespace CatalogService.Modules.Catalog.Features.Products.FindBySku;

public static class FindBySkuMappings
{


    public static FindBySkuResponse ToResponse(this FindBySkuResult result) =>
        new(result.Sku);

}
