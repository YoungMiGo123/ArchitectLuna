
using CatalogService.Modules.Catalog.Features.Products.UpdateProduct.Contracts;


namespace CatalogService.Modules.Catalog.Features.Products.UpdateProduct;

public static class UpdateProductMappings
{

    public static UpdateProductCommand ToCommand(this UpdateProductRequest request, Guid id) =>
        new(id, request.Sku, request.Name, request.PriceCents);



    public static UpdateProductResponse ToResponse(this UpdateProductResult result) =>
        new(result.Id);

}
