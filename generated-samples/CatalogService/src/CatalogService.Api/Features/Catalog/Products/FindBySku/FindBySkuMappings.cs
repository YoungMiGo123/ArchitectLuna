using CatalogService.Features.Catalog.Products.FindBySku.Contracts;

namespace CatalogService.Features.Catalog.Products.FindBySku;

public static class FindBySkuMappings
{
    public static FindBySkuResponse ToResponse(this FindBySkuResult result) =>
        new(result.Sku);
}
