
using ShopApi.Features.Catalog.UpdateProduct.Contracts;


namespace ShopApi.Features.Catalog.UpdateProduct;

public static class UpdateProductMappings
{

    public static UpdateProductCommand ToCommand(this UpdateProductRequest request, Guid id) =>
        new(id, request.Sku, request.Name, request.Description, request.PriceCents, request.Currency, request.IsPublished);



    public static UpdateProductResponse ToResponse(this UpdateProductResult result) =>
        new(result.Id);

}
