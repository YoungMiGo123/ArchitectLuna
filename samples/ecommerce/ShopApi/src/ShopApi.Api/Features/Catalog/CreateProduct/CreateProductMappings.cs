
using ShopApi.Features.Catalog.CreateProduct.Contracts;


namespace ShopApi.Features.Catalog.CreateProduct;

public static class CreateProductMappings
{

    public static CreateProductCommand ToCommand(this CreateProductRequest request) =>
        new(request.Sku, request.Name, request.Description, request.PriceCents, request.Currency, request.IsPublished);



    public static CreateProductResponse ToResponse(this CreateProductResult result) =>
        new(result.Id);

}
