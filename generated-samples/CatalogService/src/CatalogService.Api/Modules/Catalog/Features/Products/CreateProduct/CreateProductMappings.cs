
using CatalogService.Modules.Catalog.Features.Products.CreateProduct.Contracts;


namespace CatalogService.Modules.Catalog.Features.Products.CreateProduct;

public static class CreateProductMappings
{

    public static CreateProductCommand ToCommand(this CreateProductRequest request) =>
        new(request.Sku, request.Name, request.PriceCents);



    public static CreateProductResponse ToResponse(this CreateProductResult result) =>
        new(result.Id);

}
